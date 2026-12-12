using EStudy.Application.Common;

namespace EStudy.Application.Identity;

// All state changes participate in the security transaction opened by BeginAsync.
public interface IAdminMfaStateStore
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task<long> ReadAuthorizationEpochAsync(Guid userId, CancellationToken ct);
    Task<long> AdvanceAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<bool> HasFactorAsync(Guid userId, CancellationToken ct);
    Task<AdminMfaFactorState?> FindFactorAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<AdminMfaSessionState?> ReadSessionAsync(
        Guid sessionId,
        CancellationToken ct
    );
    Task<AdminMfaSessionState?> LoadSessionAsync(
        Guid sessionId,
        CancellationToken ct
    );
    Task<AdminMfaSessionState?> LoadOwnedSessionAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken ct
    );
    Task<IReadOnlyList<DateTimeOffset>> GetOrCreateFailureHistoryAsync(
        Guid userId,
        CancellationToken ct
    );
    Task RecordFailureAsync(
        Guid userId,
        DateTimeOffset now,
        CancellationToken ct
    );

    void AddSession(MfaSessionIdentity identity, long epoch);
    Task RebindSessionAsync(
        Guid sessionId,
        string stamp,
        long epoch,
        CancellationToken ct
    );
    Task<AdminMfaSessionState> StartChallengeAsync(
        Guid sessionId,
        Guid challengeId,
        string operation,
        DateTimeOffset now,
        string? protectedSecret,
        bool passwordVerified,
        CancellationToken ct
    );
    Task<AdminMfaSessionState> IssueProofAsync(
        Guid sessionId,
        long epoch,
        DateTimeOffset now,
        DateTimeOffset sessionExpiry,
        CancellationToken ct
    );
    Task RevokeSessionAsync(
        Guid sessionId,
        DateTimeOffset now,
        CancellationToken ct
    );
    void AddFactor(Guid userId);
    Task<string[]> ReplaceFactorAsync(
        Guid userId,
        string protectedSecret,
        long acceptedStep,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task ConsumeTotpStepAsync(
        Guid userId,
        long step,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<bool> ConsumeRecoveryCodeAsync(
        Guid userId,
        string? code,
        DateTimeOffset now,
        CancellationToken ct
    );
    void AddAudit(AdminMfaAuditEntry entry);
}
