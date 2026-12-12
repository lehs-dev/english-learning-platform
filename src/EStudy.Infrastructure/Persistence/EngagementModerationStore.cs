using EStudy.Application.Common;
using EStudy.Domain.Engagement;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class EngagementModerationStore(
    StudyDbContext db,
    StudyDayStore studyDays,
    IEngagementModerationAuthority authority,
    TimeProvider clock
)
{
    public async Task<XpLedgerEntry> ReverseAsync(
        Guid actorId,
        Guid learnerId,
        Guid originalId,
        Guid requestId,
        string reason,
        CancellationToken ct
    )
    {
        reason = ModerationReason.Require(actorId, requestId, reason);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        await studyDays.AcquireAsync(learnerId, ct);
        await authority.RequireAsync(
            actorId,
            learnerId,
            EngagementModerationOperation.ReverseXp,
            ct
        );
        var ledger = db.Set<XpLedgerEntry>();
        var original = await ledger
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x => x.Id == originalId && x.LearnerId == learnerId,
                ct
            )
            ?? throw new UseCaseException(
                404,
                "engagement.grant_not_found",
                "Grant not found."
            );
        _ = XpReversal.Create(
            original.Id,
            original.Kind,
            original.Delta,
            actorId,
            requestId,
            reason
        );
        var replay = await ledger
            .AsNoTracking()
            .SingleOrDefaultAsync(
                x =>
                    x.ModeratedBy == actorId
                    && x.ModerationRequestId == requestId,
                ct
            );
        if (replay is not null)
        {
            if (
                replay.LearnerId != learnerId
                || replay.OriginalGrantId != originalId
                || replay.ModerationReason != reason
            )
                throw Conflict();
            await tx.CommitAsync(ct);
            return replay;
        }
        if (await ledger.AnyAsync(x => x.OriginalGrantId == originalId, ct))
            throw Conflict();
        var reversed = XpLedgerEntry.Reverse(
            original,
            actorId,
            requestId,
            reason,
            clock.GetUtcNow()
        );
        ledger.Add(reversed);
        db.Set<GovernanceAuditLog>().Add(new(reversed));
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
        return reversed;
    }

    public async Task<LeaderboardModerationEvent> ChangeExclusionAsync(
        Guid actorId,
        Guid learnerId,
        Guid requestId,
        Guid? expectedEventId,
        bool exclude,
        string reason,
        CancellationToken ct
    )
    {
        reason = ModerationReason.Require(actorId, requestId, reason);
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        await studyDays.AcquireAsync(learnerId, ct);
        await authority.RequireAsync(
            actorId,
            learnerId,
            exclude
                ? EngagementModerationOperation.ExcludeLeaderboard
                : EngagementModerationOperation.ReinstateLeaderboard,
            ct
        );
        if (
            !await db.LearningProfiles.AnyAsync(p => p.UserId == learnerId, ct)
            || await db.AccountStates.AnyAsync(
                a => a.UserId == learnerId && a.AccountKind != "Learner",
                ct
            )
        )
            throw new UseCaseException(
                404,
                "engagement.learner_not_found",
                "Learner not found."
            );
        var events = db.Set<LeaderboardModerationEvent>();
        var replay = await events
            .AsNoTracking()
            .SingleOrDefaultAsync(
                e => e.ActorId == actorId && e.RequestId == requestId,
                ct
            );
        if (replay is not null)
        {
            if (
                replay.LearnerId != learnerId
                || replay.PreviousEventId != expectedEventId
                || replay.Excluded != exclude
                || replay.Reason != reason
            )
                throw Conflict();
            await tx.CommitAsync(ct);
            return replay;
        }
        var current = await events
            .AsNoTracking()
            .SingleOrDefaultAsync(
                e =>
                    e.LearnerId == learnerId
                    && !events.Any(n => n.PreviousEventId == e.Id),
                ct
            );
        if (
            current?.Id != expectedEventId
            || (current?.Excluded ?? false) == exclude
        )
            throw Conflict();
        var change = new LeaderboardModerationEvent(
            learnerId,
            actorId,
            requestId,
            reason,
            exclude,
            current?.Id,
            clock.GetUtcNow()
        );
        events.Add(change);
        db.Set<GovernanceAuditLog>().Add(new(change));
        await SaveAsync(ct);
        await tx.CommitAsync(ct);
        return change;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            db.ChangeTracker.Clear();
            throw Conflict();
        }
    }

    private static UseCaseException Conflict() =>
        new(
            409,
            "engagement.moderation_conflict",
            "Moderation request conflicts with current history."
        );
}
