using System.Text;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace EStudy.Infrastructure.Identity;

internal sealed class PasswordRecoveryAccess(
    UserManager<IdentityUser<Guid>> users,
    StudyDbContext db,
    PasswordRecoveryThrottle throttle
) : IPasswordRecoveryAccess
{
    public async Task<PasswordResetLink?> RequestResetAsync(
        string email,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var user = await users.FindByEmailAsync(email);
        if (
            user is null
            || !await EligibleAsync(user, ct)
            || !throttle.TryAcquire(user.Id)
        )
            return null;
        var token = await users.GeneratePasswordResetTokenAsync(user);
        return new(
            user.Id,
            user.Email!,
            WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token))
        );
    }

    public async Task<string?> ResetAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        string decoded;
        try
        {
            decoded = Encoding.UTF8.GetString(
                WebEncoders.Base64UrlDecode(token)
            );
        }
        catch (FormatException)
        {
            return null;
        }
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || !await EligibleAsync(user, ct))
            return null;

        // Identity validates purpose, user, security stamp and expiry; atomically saves
        // hash and a new security stamp using the concurrency stamp. A concurrent stale
        // reset fails rather than overwriting the winning password.
        var result = await users.ResetPasswordAsync(user, decoded, password);
        if (!result.Succeeded)
            return null;
        await AuthorizationEpochs.AdvanceAsync(db, [user.Id], ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return user.Email;
    }

    private async Task<bool> EligibleAsync(
        IdentityUser<Guid> user,
        CancellationToken ct
    )
    {
        if (string.IsNullOrEmpty(user.Email) || !user.EmailConfirmed)
            return false;
        var state = await db.AccountStates.FindAsync([user.Id], ct);
        // A Teacher can reset only via its independently verified email.
        // The linked Learner email is never consulted or copied.
        if (state?.AccountKind == "Teacher")
            return await TeacherCredentialEligibility.IsEligibleAsync(
                db,
                user,
                state,
                ct
            );
        return state is null
            || (
                !state.IsSuspended
                && state.ActivationState == "Active"
                && state.AccountKind == "Learner"
            );
    }
}
