using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class RegistrationAccess(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users,
    RoleManager<IdentityRole<Guid>> roles,
    TimeProvider clock
) : IRegistrationAccess
{
    public async Task<EmailConfirmation?> RegisterLearnerAsync(
        LearnerRegistration input,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var user = new IdentityUser<Guid>
        {
            Id = Guid.NewGuid(),
            UserName = input.Email,
            Email = input.Email,
            LockoutEnabled = true,
        };
        try
        {
            await using var tx = await GovernanceSecurityTransaction.BeginAsync(
                db,
                ct
            );
            await RequireLearnerRoleAsync(db, roles, ct);
            var created = await users.CreateAsync(user, input.Password);
            if (!created.Succeeded)
            {
                if (IsDuplicateIdentity(created))
                    return null;
                if (
                    created.Errors.Any(e =>
                        e.Code is "InvalidUserName" or "InvalidEmail"
                    )
                )
                    throw new UseCaseException(
                        400,
                        "identity.invalid_email",
                        "Provide a supported email address."
                    );
                if (
                    created.Errors.Any(e =>
                        e.Code.StartsWith("Password", StringComparison.Ordinal)
                    )
                )
                    throw new UseCaseException(
                        400,
                        "identity.invalid_password",
                        "Password does not meet the requirements."
                    );
                throw new InvalidOperationException(
                    "Identity registration failed unexpectedly."
                );
            }
            if (!(await users.AddToRoleAsync(user, "Learner")).Succeeded)
                throw new InvalidOperationException(
                    "Learner role assignment failed."
                );
            db.AccountStates.Add(
                AccountState.NewLearner(
                    user.Id,
                    input.DisplayName,
                    clock.GetUtcNow()
                )
            );
            await AuthorizationEpochs.AdvanceAsync(db, [user.Id], ct);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch (DbUpdateException ex) when (IsDuplicateIdentity(ex))
        {
            // SQL unique indexes are authoritative when two requests race.
            db.ChangeTracker.Clear();
            return null;
        }
        return await CreateConfirmationAsync(user);
    }

    public async Task<EmailConfirmation?> GetConfirmationAsync(
        string email,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var user = await users.FindByEmailAsync(email);
        if (user is null || user.EmailConfirmed || user.Email is null)
            return null;
        var state = await db.AccountStates.FindAsync([user.Id], ct);
        if (
            state is not null
            && (state.IsSuspended || state.AccountKind != "Learner")
        )
            return null;
        // Also permits existing M0 email accounts to confirm without guessing their account kind.
        return await CreateConfirmationAsync(user);
    }

    public async Task<bool> ConfirmEmailAsync(
        Guid userId,
        string token,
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
            return false;
        }
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || user.Email is null || user.EmailConfirmed)
            return false;
        var state = await db.AccountStates.FindAsync([user.Id], ct);
        if (
            state is not null
            && (state.IsSuspended || state.AccountKind != "Learner")
        )
            return false;
        if (!(await users.ConfirmEmailAsync(user, decoded)).Succeeded)
            return false;
        await AuthorizationEpochs.AdvanceAsync(db, [user.Id], ct);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return true;
    }

    private async Task<EmailConfirmation> CreateConfirmationAsync(
        IdentityUser<Guid> user
    )
    {
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        return new(
            user.Id,
            user.Email!,
            WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token))
        );
    }

    internal static async Task RequireLearnerRoleAsync(
        StudyDbContext db,
        RoleManager<IdentityRole<Guid>> roles,
        CancellationToken ct
    )
    {
        var learner = await roles.FindByNameAsync("Learner");
        if (
            learner is null
            || (await roles.GetClaimsAsync(learner)).Count != 0
            || await db.Set<RoleGovernanceState>()
                .AnyAsync(
                    s => s.RoleId == learner.Id && s.ArchivedAt != null,
                    ct
                )
            || await db.Set<GovernedRoleGrant>()
                .AnyAsync(g => g.RoleId == learner.Id, ct)
        )
            throw new InvalidOperationException(
                "Learner role is not safely initialized."
            );
    }

    internal static bool IsDuplicateIdentity(IdentityResult result) =>
        result.Errors.Any()
        && result.Errors.All(e =>
            e.Code is "DuplicateEmail" or "DuplicateUserName"
        );

    internal static bool IsDuplicateIdentity(DbUpdateException ex) =>
        ex.InnerException is SqlException sql
        && sql.Errors.Cast<SqlError>()
            .Any(e =>
                e.Number is 2601 or 2627
                && (
                    e.Message.Contains("'EmailIndex'", StringComparison.Ordinal)
                    || e.Message.Contains(
                        "'UserNameIndex'",
                        StringComparison.Ordinal
                    )
                )
            );
}
