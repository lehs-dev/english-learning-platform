using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class IdentityAccess(
    UserManager<IdentityUser<Guid>> users,
    SignInManager<IdentityUser<Guid>> signIn,
    StudyDbContext db
) : IIdentityAccess
{
    public async Task<bool> LoginAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var user = await users.FindByEmailAsync(email);
        if (user is null || !user.EmailConfirmed)
            return false;
        var state = await db.AccountStates.FindAsync([user.Id], ct);
        if (
            state is not null
            && (
                state.IsSuspended
                || state.ActivationState != "Active"
                || state.AccountKind == "Teacher"
            )
        )
            return false;
        var result = await signIn.PasswordSignInAsync(
            user,
            password,
            isPersistent: rememberMe,
            lockoutOnFailure: true
        );
        return result.Succeeded;
    }

    public async Task LogoutAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        await signIn.SignOutAsync();
    }

    public async Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        // Never resolve current authority from tracked Identity entities or cookie role claims.
        // Privileged mutations must call this again after acquiring the shared security lock.
        var user = await db
            .Users.AsNoTracking()
            .SingleOrDefaultAsync(u => u.Id == userId, ct);
        if (user is null || await users.IsLockedOutAsync(user))
            return null;
        var state = await db
            .AccountStates.AsNoTracking()
            .SingleOrDefaultAsync(s => s.UserId == userId, ct);
        if (state?.AccountKind == "Teacher")
        {
            if (
                !await TeacherCredentialEligibility.IsEligibleAsync(
                    db,
                    user,
                    state,
                    ct
                )
            )
                return null;
        }
        else if (
            !user.EmailConfirmed
            || state is not null
                && (state.IsSuspended || state.ActivationState != "Active")
        )
            return null;
        return new Actor(
            userId,
            await CurrentIdentityGrants.ReadGovernanceAsync(db, userId, ct),
            state?.AccountKind ?? "Learner"
        );
    }
}
