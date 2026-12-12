namespace EStudy.Infrastructure.Persistence;

// No production implementation or endpoint until the approved governance
// catalogue, common security lock and bound MFA proof are available.
// A future adapter must re-read current permission, actor/target state and
// scope inside the transaction, after the governance and learner locks;
// caller input alone is never authority.
internal interface IEngagementModerationAuthority
{
    Task RequireAsync(
        Guid actorId,
        Guid learnerId,
        EngagementModerationOperation operation,
        CancellationToken ct
    );
}
