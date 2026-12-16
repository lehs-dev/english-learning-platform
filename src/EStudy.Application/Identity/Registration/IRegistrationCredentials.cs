using EStudy.Application.Identity.Access;
using EStudy.Application.Identity.Accounts.Registration;

namespace EStudy.Application.Identity;

public interface IRegistrationCredentials
{
    Task<AccountIdentityCreationResult> CreateAsync(
        Guid userId,
        string email,
        string password,
        CancellationToken ct
    );
    Task<bool> AssignLearnerRoleAsync(Guid userId, CancellationToken ct);
    Task<IdentityCredentialSnapshot?> LoadByEmailAsync(
        string email,
        CancellationToken ct
    );
    Task<IdentityCredentialSnapshot?> LoadByIdAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<string> GenerateConfirmationTokenAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<bool> ConfirmEmailAsync(
        Guid userId,
        string token,
        CancellationToken ct
    );
}
