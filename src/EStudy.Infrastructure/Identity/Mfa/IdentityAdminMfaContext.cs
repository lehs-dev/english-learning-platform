using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class IdentityAdminMfaContext(
    StudyDbContext db,
    MfaSessionContext sessions,
    UserManager<IdentityUser<Guid>> users
) : IAdminMfaIdentityContext
{
    private IdentityUser<Guid>? accountSnapshot;

    public Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct) =>
        sessions.ReadAsync();

    public async Task<AdminMfaAccount?> FindAccountAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        accountSnapshot = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == userId, ct);
        var user = accountSnapshot;
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (user is null || state is null)
            return null;
        return new(
            user.EmailConfirmed,
            !string.IsNullOrEmpty(user.PasswordHash),
            user.SecurityStamp,
            user.LockoutEnabled,
            user.LockoutEnd,
            state.AccountKind,
            state.ActivationState,
            state.ActivatedAt,
            state.IsSuspended
        );
    }

    public async Task<bool> HasAdministratorAccessAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        (
            await CurrentIdentityGrants.ReadGovernanceAsync(db, userId, ct)
        ).Contains(Permissions.AdminAccess);

    public Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    )
    {
        var user = accountSnapshot;
        if (user is null || user.Id != userId)
            throw new InvalidOperationException(
                "Read the MFA account before verifying its password."
            );
        // MFA checks a credential without triggering login lockout or password rehashing.
        return Task.FromResult(
            users.PasswordHasher.VerifyHashedPassword(
                user,
                user.PasswordHash!,
                password
            ) != PasswordVerificationResult.Failed
        );
    }
}
