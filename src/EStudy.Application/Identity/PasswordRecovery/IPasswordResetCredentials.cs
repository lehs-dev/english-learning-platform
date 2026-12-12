using EStudy.Application.Identity.Access;

namespace EStudy.Application.Identity;

public interface IPasswordResetCredentials
{
    Task<IdentityCredentialSnapshot?> LoadByEmailAsync(
        string email,
        CancellationToken ct
    );
    Task<IdentityCredentialSnapshot?> LoadByIdAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<string> GenerateResetTokenAsync(Guid userId, CancellationToken ct);
    Task<bool> ResetPasswordAsync(
        Guid userId,
        string token,
        string password,
        CancellationToken ct
    );
}
