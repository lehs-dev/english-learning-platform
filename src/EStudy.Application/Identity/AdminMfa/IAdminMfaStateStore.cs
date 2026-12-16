using EStudy.Application.Common;
using EStudy.Domain.Identity;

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
    void WriteFailureHistory(
        Guid userId,
        IReadOnlyList<DateTimeOffset> failures
    );
    AdminMfaSessionState AddSession(MfaSessionIdentity identity, long epoch);

    // The session must be loaded for update or added in the current transaction.
    void UpdateSession(AdminMfaSessionState session);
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
