using EStudy.Application.Identity.Access;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Access;

internal sealed class IdentitySessionCredentials(
    StudyDbContext db,
    UserManager<IdentityUser<Guid>> users,
    SignInManager<IdentityUser<Guid>> signIn
) : IIdentitySessionCredentials
{
    private readonly LoadedIdentityUsers loadedUsers = new();

    public async Task<IdentityCredentialSnapshot?> LoadByEmailAsync(
        string email,
        CancellationToken ct
    ) => loadedUsers.Remember(await users.FindByEmailAsync(email));

    public async Task<IdentityCredentialSnapshot?> ReadAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        loadedUsers.Remember(
            await db
                .Users.AsNoTracking()
                .SingleOrDefaultAsync(user => user.Id == userId, ct)
        );

    public Task<bool> IsLockedOutAsync(Guid userId, CancellationToken ct) =>
        users.IsLockedOutAsync(loadedUsers.Require(userId));

    public async Task<bool> PasswordSignInAsync(
        Guid userId,
        string password,
        bool rememberMe,
        CancellationToken ct
    ) =>
        (
            await signIn.PasswordSignInAsync(
                loadedUsers.Require(userId),
                password,
                rememberMe,
                lockoutOnFailure: true
            )
        ).Succeeded;

    public Task SignOutAsync(CancellationToken ct) => signIn.SignOutAsync();
}
