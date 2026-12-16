using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class SqlAdminMfaStateStore(StudyDbContext db)
    : IAdminMfaStateStore
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public async Task SaveAsync(CancellationToken ct) =>
        await db.SaveChangesAsync(ct);

    public Task<long> ReadAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    ) => AuthorizationEpochs.ReadAsync(db, userId, ct);

    public async Task<long> AdvanceAuthorizationEpochAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        await AuthorizationEpochs.AdvanceAsync(db, [userId], ct);
        // The epoch may have been added or changed within the current transaction.
        return db.Set<AccountGovernanceState>()
            .Local.Single(x => x.UserId == userId)
            .AuthorizationEpoch;
    }

    public Task<bool> HasFactorAsync(Guid userId, CancellationToken ct) =>
        db.Set<AdminMfaFactor>()
            .AsNoTracking()
            .AnyAsync(x => x.UserId == userId, ct);

    public async Task<AdminMfaFactorState?> FindFactorAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var factor = await db.Set<AdminMfaFactor>()
            .SingleOrDefaultAsync(x => x.UserId == userId, ct);
        return factor is null
            ? null
            : new(
                factor.UserId,
                factor.ProtectedSecret,
                factor.LastAcceptedStep
            );
    }

    public async Task<AdminMfaSessionState?> ReadSessionAsync(
        Guid sessionId,
        CancellationToken ct
    )
    {
        var session = await db.Set<AdminMfaSession>()
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.SessionId == sessionId, ct);
        return session is null ? null : Snapshot(session);
    }

    public async Task<AdminMfaSessionState?> LoadSessionAsync(
        Guid sessionId,
        CancellationToken ct
    )
    {
        var session = await db.Set<AdminMfaSession>()
            .SingleOrDefaultAsync(x => x.SessionId == sessionId, ct);
        return session is null ? null : Snapshot(session);
    }

    public async Task<AdminMfaSessionState?> LoadOwnedSessionAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken ct
    )
    {
        var session = await db.Set<AdminMfaSession>()
            .SingleOrDefaultAsync(
                x => x.SessionId == sessionId && x.UserId == userId,
                ct
            );
        return session is null ? null : Snapshot(session);
    }

    public async Task<
        IReadOnlyList<DateTimeOffset>
    > GetOrCreateFailureHistoryAsync(Guid userId, CancellationToken ct)
    {
        var throttle = await GetOrCreateThrottleAsync(userId, ct);
        return throttle.ReadHistory();
    }

    public void WriteFailureHistory(
        Guid userId,
        IReadOnlyList<DateTimeOffset> failures
    ) =>
        db.Set<AdminMfaThrottle>()
            .Local.Single(row => row.UserId == userId)
            .SetHistory(failures);

    public AdminMfaSessionState AddSession(
        MfaSessionIdentity identity,
        long epoch
    )
    {
        var row = new AdminMfaSession(
            identity.SessionId,
            identity.UserId,
            identity.Stamp,
            epoch
        );
        db.Set<AdminMfaSession>().Add(row);
        return Snapshot(row);
    }

    public void UpdateSession(AdminMfaSessionState session)
    {
        var row = db.Set<AdminMfaSession>()
            .Local.Single(row =>
                row.SessionId == session.SessionId
                && row.UserId == session.UserId
            );
        db.Entry(row).CurrentValues.SetValues(session);
    }

    public void AddFactor(Guid userId) =>
        db.Set<AdminMfaFactor>().Add(new(userId));

    public async Task<string[]> ReplaceFactorAsync(
        Guid userId,
        string protectedSecret,
        long acceptedStep,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        (await RequireFactorAsync(userId, ct)).Replace(
            protectedSecret,
            acceptedStep,
            now
        );

    public async Task ConsumeTotpStepAsync(
        Guid userId,
        long step,
        DateTimeOffset now,
        CancellationToken ct
    ) => (await RequireFactorAsync(userId, ct)).ConsumeStep(step, now);

    public async Task<bool> ConsumeRecoveryCodeAsync(
        Guid userId,
        string? code,
        DateTimeOffset now,
        CancellationToken ct
    ) => (await RequireFactorAsync(userId, ct)).ConsumeRecovery(code, now);

    public void AddAudit(AdminMfaAuditEntry entry) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    entry.UserId,
                    entry.Action,
                    "Account",
                    entry.UserId,
                    entry.OccurredAt,
                    entry.CorrelationId,
                    entry.SafeDetails,
                    entry.Outcome
                )
            );

    private async Task<AdminMfaFactor> RequireFactorAsync(
        Guid userId,
        CancellationToken ct
    ) =>
        db.Set<AdminMfaFactor>().Local.SingleOrDefault(x => x.UserId == userId)
        ?? await db.Set<AdminMfaFactor>()
            .SingleAsync(x => x.UserId == userId, ct);

    private async Task<AdminMfaThrottle> GetOrCreateThrottleAsync(
        Guid userId,
        CancellationToken ct
    )
    {
        var throttle = db.Set<AdminMfaThrottle>()
            .Local.SingleOrDefault(x => x.UserId == userId)
            ?? await db.Set<AdminMfaThrottle>()
                .SingleOrDefaultAsync(x => x.UserId == userId, ct);
        if (throttle is null)
        {
            throttle = new(userId);
            db.Set<AdminMfaThrottle>().Add(throttle);
        }
        return throttle;
    }

    private static AdminMfaSessionState Snapshot(AdminMfaSession session) =>
        new(
            session.SessionId,
            session.UserId,
            session.SecurityStamp,
            session.AuthorizationEpoch
        )
        {
            RevokedAt = session.RevokedAt,
            ChallengeId = session.ChallengeId,
            ChallengeKind = session.ChallengeKind,
            ChallengeExpiresAt = session.ChallengeExpiresAt,
            PendingProtectedSecret = session.PendingProtectedSecret,
            PasswordVerifiedAt = session.PasswordVerifiedAt,
            ProofIssuedAt = session.ProofIssuedAt,
            ProofExpiresAt = session.ProofExpiresAt,
            StepUpAt = session.StepUpAt,
        };
}
