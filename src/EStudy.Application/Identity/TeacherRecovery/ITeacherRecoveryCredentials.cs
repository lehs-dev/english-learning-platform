using EStudy.Application.Identity.Access;

namespace EStudy.Application.Identity;

public interface ITeacherRecoveryCredentials
{
    Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct);
    Task<IdentityCredentialSnapshot?> LoadCurrentAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<bool> IsLockedOutAsync(Guid userId, CancellationToken ct);
    Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    );
    Task<bool> RecordFailedPasswordAsync(Guid userId, CancellationToken ct);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct);
    Task<string> GenerateEmailChangeTokenAsync(
        Guid userId,
        string email,
        CancellationToken ct
    );
    Task<bool> ChangeEmailAsync(
        Guid userId,
        string email,
        string token,
        CancellationToken ct
    );
}
