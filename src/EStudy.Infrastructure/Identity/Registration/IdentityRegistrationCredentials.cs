using EStudy.Application.Identity;
using EStudy.Application.Identity.Access;
using EStudy.Application.Identity.Accounts;
using EStudy.Application.Identity.Accounts.Registration;
using EStudy.Infrastructure.Identity.Access;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Registration;

internal sealed class IdentityRegistrationCredentials(
    UserManager<IdentityUser<Guid>> users
) : IRegistrationCredentials
{
    private readonly LoadedIdentityUsers loadedUsers = new();

    public async Task<AccountIdentityCreationResult> CreateAsync(
        Guid userId,
        string email,
        string password,
        CancellationToken ct
    )
    {
        var user = new IdentityUser<Guid>
        {
            Id = userId,
            UserName = email,
            Email = email,
            LockoutEnabled = true,
        };
        IdentityResult result;
        try
        {
            result = await users.CreateAsync(user, password);
        }
        catch (DbUpdateException error)
            when (IdentityWriteErrors.IsDuplicateIdentity(error))
        {
            throw new DuplicateAccountIdentityException(error);
        }
        if (result.Succeeded)
        {
            loadedUsers.Remember(user);
            return AccountIdentityCreationResult.Created;
        }
        if (IdentityWriteErrors.IsDuplicateIdentity(result))
            return AccountIdentityCreationResult.Duplicate;
        if (
            result.Errors.Any(error =>
                error.Code is "InvalidUserName" or "InvalidEmail"
            )
        )
            return AccountIdentityCreationResult.InvalidEmail;
        if (
            result.Errors.Any(error =>
                error.Code.StartsWith("Password", StringComparison.Ordinal)
            )
        )
            return AccountIdentityCreationResult.InvalidPassword;
        return AccountIdentityCreationResult.Failed;
    }

    public async Task<bool> AssignLearnerRoleAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        try
        {
            return (
                await users.AddToRoleAsync(
                    loadedUsers.Require(userId),
                    "Learner"
                )
            ).Succeeded;
        }
        catch (DbUpdateException error)
            when (IdentityWriteErrors.IsDuplicateIdentity(error))
        {
            throw new DuplicateAccountIdentityException(error);
        }
    }

    public async Task<IdentityCredentialSnapshot?> LoadByEmailAsync(
        string email,
        CancellationToken ct
    ) => loadedUsers.Remember(await users.FindByEmailAsync(email));

    public async Task<IdentityCredentialSnapshot?> LoadByIdAsync(
        Guid userId,
        CancellationToken ct
    ) => loadedUsers.Remember(await users.FindByIdAsync(userId.ToString()));

    public Task<string> GenerateConfirmationTokenAsync(
        Guid userId,
        CancellationToken ct
    ) => users.GenerateEmailConfirmationTokenAsync(loadedUsers.Require(userId));

    public async Task<bool> ConfirmEmailAsync(
        Guid userId,
        string token,
        CancellationToken ct
    ) =>
        (
            await users.ConfirmEmailAsync(loadedUsers.Require(userId), token)
        ).Succeeded;
}
