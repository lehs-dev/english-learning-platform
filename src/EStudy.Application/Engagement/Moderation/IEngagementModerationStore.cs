using EStudy.Application.Common;
using EStudy.Application.Identity.AccountAdministration.Mutations;

namespace EStudy.Application.Engagement;

public interface IEngagementModerationStore
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    Task<IReadOnlyList<ModerationGrant>> ReadGrantsAsync(
        Guid learnerId,
        int offset,
        int take,
        CancellationToken ct
    );
    Task<XpModerationEntry?> ReadOriginalAsync(
        Guid learnerId,
        Guid originalId,
        CancellationToken ct
    );
    Task<XpModerationEntry?> FindReversalReplayAsync(
        Guid actorId,
        Guid requestId,
        CancellationToken ct
    );
    Task<bool> HasReversalAsync(Guid originalId, CancellationToken ct);
    Task<LeaderboardModerationState?> FindExclusionReplayAsync(
        Guid actorId,
        Guid requestId,
        CancellationToken ct
    );
    Task<LeaderboardModerationState?> ReadCurrentExclusionAsync(
        Guid learnerId,
        CancellationToken ct
    );
    void AddReversal(XpReversalWrite reversal);
    void AddExclusion(LeaderboardModerationState change);
    void AddAudit(GovernanceMutationAudit audit);
    Task<bool> TrySaveAsync(CancellationToken ct);
}
