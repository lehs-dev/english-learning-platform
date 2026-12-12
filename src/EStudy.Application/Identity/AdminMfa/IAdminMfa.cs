namespace EStudy.Application.Identity;

// Identity comes from the authenticated server session, not these inputs.
public interface IAdminMfa
{
    Task RevokeCurrentAsync(CancellationToken ct);
    Task<AdminMfaStatus> StatusAsync(CancellationToken ct);
    Task<AdminMfaChallengeView> StartAsync(
        AdminMfaStartInput input,
        CancellationToken ct
    );
    Task<AdminMfaVerified> VerifyAsync(
        AdminMfaVerifyInput input,
        CancellationToken ct
    );
    Task<AdminMfaStatus> RequireWorkspaceAsync(
        bool sensitive,
        CancellationToken ct
    );
}
