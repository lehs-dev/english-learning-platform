using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Authentication;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Accounts.Authentication;

internal sealed class IdentityAccountSignInStore(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users,
    SignInManager<IdentityUser<Guid>> signIn
) : IAccountSignInStore
{
    private readonly Dictionary<Guid, IdentityUser<Guid>> loadedUsers = [];

    public async Task<Guid?> FindByEmailAsync(
        string email,
        CancellationToken ct
    ) => Remember(await users.FindByEmailAsync(email));

    public async Task<Guid?> FindByNameAsync(
        string userName,
        CancellationToken ct
    ) => Remember(await users.FindByNameAsync(userName));

    public async Task<Guid?> FindByIdAsync(
        Guid accountId,
        CancellationToken ct
    ) => Remember(await users.FindByIdAsync(accountId.ToString()));

    public Task<AccountAccessSnapshot?> ReadAccessAsync(
        Guid accountId,
        CancellationToken ct
    ) =>
        db
            .AccountStates.AsNoTracking()
            .Where(state => state.UserId == accountId)
            .Select(state => new AccountAccessSnapshot(
                state.UserId,
                state.AccountKind,
                state.ActivationState,
                state.IsSuspended,
                state.Rev
            ))
            .SingleOrDefaultAsync(ct);

    public async Task<bool> PasswordSignInAsync(
        Guid accountId,
        string password,
        bool persistent,
        CancellationToken ct
    )
    {
        var user = loadedUsers.GetValueOrDefault(accountId)
            ?? await users.FindByIdAsync(accountId.ToString());
        return user is not null
            && (
                await signIn.PasswordSignInAsync(
                    user,
                    password,
                    isPersistent: persistent,
                    lockoutOnFailure: true
                )
            ).Succeeded;
    }

    private Guid? Remember(IdentityUser<Guid>? user)
    {
        if (user is null)
            return null;
        loadedUsers[user.Id] = user;
        return user.Id;
    }
}
