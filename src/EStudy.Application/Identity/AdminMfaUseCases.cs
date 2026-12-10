namespace EStudy.Application.Identity;

public sealed record AdminMfaStatus(bool Enrolled, bool Verified, DateTimeOffset? ExpiresAt, bool StepUp);
public sealed record AdminMfaStartInput(string Operation, string? Password, Guid ExpectedAccountId);
public sealed record AdminMfaChallengeView(Guid ChallengeId, DateTimeOffset ExpiresAt, string? SetupKey);
public sealed record AdminMfaVerifyInput(Guid ChallengeId, string Code, string? Method, string? OldCode,
    string? OldMethod, Guid ExpectedAccountId);
public sealed record AdminMfaVerified(AdminMfaStatus Status, IReadOnlyList<string>? RecoveryCodes);

// Identity comes from the authenticated server session, not these inputs.
public interface IAdminMfa
{
    Task RevokeCurrentAsync(CancellationToken ct);
    Task<AdminMfaStatus> StatusAsync(CancellationToken ct);
    Task<AdminMfaChallengeView> StartAsync(AdminMfaStartInput input, CancellationToken ct);
    Task<AdminMfaVerified> VerifyAsync(AdminMfaVerifyInput input, CancellationToken ct);
    Task<AdminMfaStatus> RequireWorkspaceAsync(bool sensitive, CancellationToken ct);
}
