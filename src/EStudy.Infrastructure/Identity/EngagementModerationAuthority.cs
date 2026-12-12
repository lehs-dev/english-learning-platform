using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal sealed class EngagementModerationAuthority(
    StudyDbContext db,
    GovernanceAuthority authority
) : IEngagementModerationAuthority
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
            _ => throw GovernanceAuthority.Denied(),
        };
        var actor = await authority.RequireAsync(permission, false, true, ct);
        if (actor.UserId != actorId)
            throw GovernanceAuthority.Denied();
        await RequireTargetAsync(actor, learnerId, ct);
    }

    internal async Task RequireTargetAsync(
        CurrentGovernanceActor actor,
        Guid learnerId,
        CancellationToken ct
    )
    {
        if (
            actor.UserId == learnerId
            || !actor.Scopes.Contains(UserManagementScope.AllLearners)
            || !await db.AccountStates.AnyAsync(
                x => x.UserId == learnerId && x.AccountKind == "Learner",
                ct
            )
            || !await db.LearningProfiles.AnyAsync(
                x => x.UserId == learnerId,
                ct
            )
            || (
                await CurrentIdentityGrants.ReadGovernanceAsync(
                    db,
                    learnerId,
                    ct
                )
            ).Contains(Permissions.AdminAccess)
        )
            throw new UseCaseException(
                404,
                "engagement.learner_not_found",
                "Learner not found."
            );
    }
}
