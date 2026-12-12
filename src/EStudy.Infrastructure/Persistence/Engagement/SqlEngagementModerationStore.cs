using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Domain.Engagement;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlEngagementModerationStore(StudyDbContext db)
    : IEngagementModerationStore
{
    private IQueryable<XpLedgerEntry> Ledger =>
        db.Set<XpLedgerEntry>().AsNoTracking();
    private IQueryable<LeaderboardModerationEvent> Events =>
        db.Set<LeaderboardModerationEvent>().AsNoTracking();

    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public async Task<IReadOnlyList<ModerationGrant>> ReadGrantsAsync(
        Guid learnerId,
        int offset,
        int take,
        CancellationToken ct
    )
    {
        var ledger = Ledger;
        var grants = await ledger
            .Where(row =>
                row.LearnerId == learnerId && row.Kind != XpGrantKind.Reversal
            )
            .OrderByDescending(row => row.OccurredAt)
            .ThenBy(row => row.Id)
            .Skip(offset)
            .Take(take)
            .Select(row => new
            {
                row.Id,
                row.Kind,
                row.Delta,
                row.OccurredAt,
                Reversed = ledger.Any(reversal =>
                    reversal.OriginalGrantId == row.Id
                ),
            })
            .ToListAsync(ct);
        return grants
            .Select(row => new ModerationGrant(
                row.Id,
                row.Kind.ToString(),
                row.Delta,
                row.OccurredAt,
                row.Reversed
            ))
            .ToArray();
    }

    public async Task<XpModerationEntry?> ReadOriginalAsync(
        Guid learnerId,
        Guid originalId,
        CancellationToken ct
    ) =>
        Entry(
            await Ledger.SingleOrDefaultAsync(
                row => row.Id == originalId && row.LearnerId == learnerId,
                ct
            )
        );

    public async Task<XpModerationEntry?> FindReversalReplayAsync(
        Guid actorId,
        Guid requestId,
        CancellationToken ct
    ) =>
        Entry(
            await Ledger.SingleOrDefaultAsync(
                row =>
                    row.ModeratedBy == actorId
                    && row.ModerationRequestId == requestId,
                ct
            )
        );

    public Task<bool> HasReversalAsync(Guid originalId, CancellationToken ct) =>
        Ledger.AnyAsync(row => row.OriginalGrantId == originalId, ct);

    public async Task<LeaderboardModerationState?> FindExclusionReplayAsync(
        Guid actorId,
        Guid requestId,
        CancellationToken ct
    ) =>
        State(
            await Events.SingleOrDefaultAsync(
                row => row.ActorId == actorId && row.RequestId == requestId,
                ct
            )
        );

    public async Task<LeaderboardModerationState?> ReadCurrentExclusionAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        var events = Events;
        return State(
            await events.SingleOrDefaultAsync(
                row =>
                    row.LearnerId == learnerId
                    && !events.Any(next => next.PreviousEventId == row.Id),
                ct
            )
        );
    }

    public void AddReversal(XpReversalWrite reversal) =>
        db.Set<XpLedgerEntry>().Add(new(reversal));

    public void AddExclusion(LeaderboardModerationState change) =>
        db.Set<LeaderboardModerationEvent>().Add(new(change));

    public void AddAudit(GovernanceMutationAudit audit) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    audit.ActorId,
                    audit.Action,
                    audit.TargetType,
                    audit.TargetId,
                    audit.At,
                    audit.CorrelationId,
                    audit.Details
                )
            );

    public async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException error)
            when (error.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    private static XpModerationEntry? Entry(XpLedgerEntry? row) =>
        row is null
            ? null
            : new(
                row.Id,
                row.LearnerId,
                row.Kind,
                row.Delta,
                row.OccurredAt,
                row.OriginalGrantId,
                row.ModeratedBy,
                row.ModerationRequestId,
                row.ModerationReason
            );

    private static LeaderboardModerationState? State(
        LeaderboardModerationEvent? row
    ) =>
        row is null
            ? null
            : new(
                row.Id,
                row.LearnerId,
                row.ActorId,
                row.RequestId,
                row.Reason,
                row.Excluded,
                row.PreviousEventId,
                row.OccurredAt
            );
}
