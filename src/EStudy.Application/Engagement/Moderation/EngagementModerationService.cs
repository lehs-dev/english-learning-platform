using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed class EngagementModerationService(
    IEngagementModerationStore store,
    IEngagementModerationIdentity identity,
    IStudyDayTransactions studyDays,
    AccountGovernanceAuthority authority,
    EngagementModerationAccess access,
    TimeProvider clock
) : IGovernedModeration
{
    public async Task<ModerationView> ReadAsync(
        Guid learnerId,
        int page,
        CancellationToken ct
    )
    {
        const int size = 30;
        if (page < 1 || page > int.MaxValue / size)
            throw new UseCaseException(
                400,
                "identity.invalid_page",
                "Invalid page."
            );
        await using var transaction = await store.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.AdminAccess,
            false,
            false,
            ct
        );
        if (
            !actor.Grants.Contains(Permissions.ReverseXp)
            && !actor.Grants.Contains(Permissions.ExcludeLeaderboard)
            && !actor.Grants.Contains(Permissions.ReinstateLeaderboard)
        )
            throw AccountGovernanceAuthority.Denied();
        await access.RequireTargetAsync(actor, learnerId, ct);
        var grants = await store.ReadGrantsAsync(
            learnerId,
            (page - 1) * size,
            size + 1,
            ct
        );
        var current = await store.ReadCurrentExclusionAsync(learnerId, ct);
        await transaction.CommitAsync(ct);
        return new(
            learnerId,
            grants.Take(size).ToArray(),
            current?.Id,
            current?.Excluded ?? false,
            page,
            grants.Count > size
        );
    }

    public async Task<ReversalReceipt> ReverseAsync(
        Guid learnerId,
        Guid originalId,
        Guid requestId,
        string reason,
        CancellationToken ct
    )
    {
        var session = await identity.ReadSessionAsync()
            ?? throw AccountGovernanceAuthority.Denied();
        var actorId = session.UserId;
        reason = ModerationReason.Require(actorId, requestId, reason);
        await using var transaction = await store.BeginAsync(ct);
        await studyDays.AcquireAsync(learnerId, ct);
        await access.RequireAsync(
            actorId,
            learnerId,
            EngagementModerationOperation.ReverseXp,
            ct
        );
        var original = await store.ReadOriginalAsync(learnerId, originalId, ct)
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
        var replay = await store.FindReversalReplayAsync(
            actorId,
            requestId,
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
            await transaction.CommitAsync(ct);
            return new(
                replay.Id,
                replay.OriginalGrantId!.Value,
                replay.Delta,
                replay.OccurredAt
            );
        }
        if (await store.HasReversalAsync(originalId, ct))
            throw Conflict();
        var reversal = XpReversalWrite.Create(
            original,
            actorId,
            requestId,
            reason,
            clock.GetUtcNow()
        );
        store.AddReversal(reversal);
        store.AddAudit(
            new(
                actorId,
                "engagement.xp.reverse",
                "XpGrant",
                original.Id,
                reversal.RecordedAt,
                reversal.Id,
                new Dictionary<string, object?> { ["reversalId"] = reversal.Id }
            )
        );
        await SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return new(
            reversal.Id,
            original.Id,
            reversal.Reversal.Delta,
            reversal.OccurredAt
        );
    }

    public async Task<ExclusionReceipt> ChangeAsync(
        Guid learnerId,
        Guid requestId,
        Guid? expectedEventId,
        bool exclude,
        string reason,
        CancellationToken ct
    )
    {
        var session = await identity.ReadSessionAsync()
            ?? throw AccountGovernanceAuthority.Denied();
        var actorId = session.UserId;
        reason = ModerationReason.Require(actorId, requestId, reason);
        await using var transaction = await store.BeginAsync(ct);
        await studyDays.AcquireAsync(learnerId, ct);
        await access.RequireAsync(
            actorId,
            learnerId,
            exclude
                ? EngagementModerationOperation.ExcludeLeaderboard
                : EngagementModerationOperation.ReinstateLeaderboard,
            ct
        );
        if (
            !await identity.HasLearningProfileAsync(learnerId, ct)
            || await identity.HasNonLearnerStateAsync(learnerId, ct)
        )
            throw new UseCaseException(
                404,
                "engagement.learner_not_found",
                "Learner not found."
            );
        var replay = await store.FindExclusionReplayAsync(
            actorId,
            requestId,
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
            await transaction.CommitAsync(ct);
            return new(replay.Id, replay.Excluded);
        }
        var current = await store.ReadCurrentExclusionAsync(learnerId, ct);
        if (
            current?.Id != expectedEventId
            || (current?.Excluded ?? false) == exclude
        )
            throw Conflict();
        var change = LeaderboardModerationState.Create(
            learnerId,
            actorId,
            requestId,
            reason,
            exclude,
            current?.Id,
            clock.GetUtcNow()
        );
        store.AddExclusion(change);
        store.AddAudit(
            new(
                actorId,
                exclude
                    ? "engagement.leaderboard.exclude"
                    : "engagement.leaderboard.reinstate",
                "Learner",
                learnerId,
                change.OccurredAt,
                change.Id,
                new Dictionary<string, object?>
                {
                    ["eventId"] = change.Id,
                    ["previousEventId"] = change.PreviousEventId,
                }
            )
        );
        await SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return new(change.Id, change.Excluded);
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        if (!await store.TrySaveAsync(ct))
            throw Conflict();
    }

    private static UseCaseException Conflict() =>
        new(
            409,
            "engagement.moderation_conflict",
            "Moderation request conflicts with current history."
        );
}
