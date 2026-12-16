using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Engagement;

public sealed class EngagementModerationAccess(
    IEngagementModerationIdentity identity,
    AccountGovernanceAuthority authority
)
{
    public async Task RequireAsync(
        Guid actorId,
        Guid learnerId,
        EngagementModerationOperation operation,
        CancellationToken ct
    )
    {
        var permission = operation switch
        {
            EngagementModerationOperation.ReverseXp => Permissions.ReverseXp,
            EngagementModerationOperation.ExcludeLeaderboard =>
                Permissions.ExcludeLeaderboard,
            EngagementModerationOperation.ReinstateLeaderboard =>
                Permissions.ReinstateLeaderboard,
            _ => throw AccountGovernanceAuthority.Denied(),
        };
        var actor = await authority.RequireAsync(permission, false, true, ct);
        if (actor.UserId != actorId)
            throw AccountGovernanceAuthority.Denied();
        await RequireTargetAsync(actor, learnerId, ct);
    }

    public async Task RequireTargetAsync(
        CurrentGovernanceActor actor,
        Guid learnerId,
        CancellationToken ct
    )
    {
        if (
            actor.UserId == learnerId
            || !actor.Scopes.Contains(UserManagementScope.AllLearners)
            || !await identity.HasLearnerStateAsync(learnerId, ct)
            || !await identity.HasLearningProfileAsync(learnerId, ct)
            || (
                await identity.ReadGovernanceGrantsAsync(learnerId, ct)
            ).Contains(Permissions.AdminAccess)
        )
            throw new UseCaseException(
                404,
                "engagement.learner_not_found",
                "Learner not found."
            );
    }
}
