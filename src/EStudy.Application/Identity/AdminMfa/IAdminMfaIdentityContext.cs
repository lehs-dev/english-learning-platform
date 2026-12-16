namespace EStudy.Application.Identity;

public interface IAdminMfaIdentityContext
{
    Task<MfaSessionIdentity?> ReadSessionAsync(CancellationToken ct);
    Task<AdminMfaAccount?> FindAccountAsync(Guid userId, CancellationToken ct);
    Task<bool> HasAdministratorAccessAsync(Guid userId, CancellationToken ct);

    // Verify the credential snapshot most recently read by FindAccountAsync.
    Task<bool> VerifyPasswordAsync(
        Guid userId,
        string password,
        CancellationToken ct
    );
}
