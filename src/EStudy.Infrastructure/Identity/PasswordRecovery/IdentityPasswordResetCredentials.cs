using EStudy.Application.Identity;
using EStudy.Application.Identity.Access;
using EStudy.Infrastructure.Identity.Access;
using Microsoft.AspNetCore.Identity;

namespace EStudy.Infrastructure.Identity;

internal sealed class IdentityPasswordResetCredentials(
    UserManager<IdentityUser<Guid>> users
) : IPasswordResetCredentials
{
    private readonly LoadedIdentityUsers loadedUsers = new();

    public async Task<IdentityCredentialSnapshot?> LoadByEmailAsync(
        string email,
        CancellationToken ct
    ) => loadedUsers.Remember(await users.FindByEmailAsync(email));

    public async Task<IdentityCredentialSnapshot?> LoadByIdAsync(
        Guid userId,
        CancellationToken ct
    ) => loadedUsers.Remember(await users.FindByIdAsync(userId.ToString()));

    public Task<string> GenerateResetTokenAsync(
        Guid userId,
        CancellationToken ct
    ) => users.GeneratePasswordResetTokenAsync(loadedUsers.Require(userId));

    public async Task<bool> ResetPasswordAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken ct
    ) =>
        (
            await users.ResetPasswordAsync(
                loadedUsers.Require(userId),
                token,
                password
            )
        ).Succeeded;
}
