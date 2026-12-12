using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class TeacherRecoveryStore(
    StudyDbContext db,
    MfaSessionContext session,
    UserManager<IdentityUser<Guid>> users,
    PasswordRecoveryThrottle throttle,
    TimeProvider clock
) : ITeacherRecoveryStore
{
    public async Task<TeacherRecoveryLink?> BeginAsync(
        Guid expectedAccountId,
        string email,
        string password,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var user = await RequireTeacherAsync(expectedAccountId, ct);
        // Initial independent recovery setup only. Replacing a verified channel
        // requires a separately approved recovery/rotation procedure.
        if (user.Email is not null || user.EmailConfirmed)
            throw Conflict();
        if (!throttle.TryAcquire(user.Id))
            throw new UseCaseException(
                429,
                "identity.recovery_rate_limited",
                "Try again later."
            );
        if (
            users.PasswordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash!,
                password
            ) == PasswordVerificationResult.Failed
        )
        {
            if (!(await users.AccessFailedAsync(user)).Succeeded)
                throw Conflict();
            await tx.CommitAsync(ct);
            throw new UseCaseException(
                403,
                "identity.reauthentication_failed",
                "Current Teacher password required."
            );
        }
        if (await users.FindByEmailAsync(email) is not null)
            return null;
        var token = await users.GenerateChangeEmailTokenAsync(user, email);
        await tx.CommitAsync(ct);
        return new(
            user.Id,
            email,
            WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token))
        );
    }

    public async Task ConfirmAsync(
        Guid expectedAccountId,
        string email,
        string token,
        CancellationToken ct
    )
    {
        string decoded;
        try
        {
            decoded = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(token)
            );
        }
        catch (FormatException)
        {
            throw Invalid();
        }
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var user = await RequireTeacherAsync(expectedAccountId, ct);
        if (
            user.Email is not null
            || user.EmailConfirmed
            || await users.FindByEmailAsync(email) is not null
        )
            throw Invalid();
        if (!(await users.ChangeEmailAsync(user, email, decoded)).Succeeded)
            throw Invalid();
        await AuthorizationEpochs.AdvanceAsync(db, [user.Id], ct);
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    user.Id,
                    "teachers.recovery.verify",
                    "Account",
                    user.Id,
                    clock.GetUtcNow(),
                    Guid.NewGuid(),
                    new { channel = "independent_email" }
                )
            );
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private async Task<IdentityUser<Guid>> RequireTeacherAsync(
        Guid expected,
        CancellationToken ct
    )
    {
        var ticket = await session.ReadAsync()
            ?? throw GovernanceAuthority.Denied();
        if (expected != ticket.UserId)
            throw Conflict();
        var user = await db.Users.SingleOrDefaultAsync(
            x => x.Id == ticket.UserId,
            ct
        );
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == ticket.UserId, ct);
        if (
            user is null
            || state is null
            || user.SecurityStamp != ticket.Stamp
            || await users.IsLockedOutAsync(user)
            || !await TeacherCredentialEligibility.IsEligibleAsync(
                db,
                user,
                state,
                ct
            )
        )
            throw GovernanceAuthority.Denied();
        return user;
    }

    private static UseCaseException Conflict() =>
        new(
            409,
            "identity.recovery_conflict",
            "Recovery state changed or channel already verified."
        );

    private static UseCaseException Invalid() =>
        new(
            400,
            "identity.invalid_confirmation",
            "Confirmation is invalid or expired."
        );
}
