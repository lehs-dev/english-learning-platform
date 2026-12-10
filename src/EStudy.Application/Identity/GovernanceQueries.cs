namespace EStudy.Application.Identity;

public sealed record GovernanceRoleView(Guid Id, string Name, string Revision, bool Archived, bool Editable, IReadOnlyList<string> Permissions);
public sealed record GovernanceAccountView(Guid Id, string Kind, string Activation, bool Suspended, Guid Revision, long Epoch, IReadOnlyList<Guid> RoleIds);
public sealed record GovernanceAuditView(Guid Id, string Action, string TargetType, Guid? TargetId, Guid? ActorId, DateTimeOffset OccurredAt, string Outcome);
public sealed record GovernancePage<T>(IReadOnlyList<T> Items, int Page, bool HasMore);
public sealed record GovernanceRolesView(GovernancePage<GovernanceRoleView> Roles, IReadOnlyList<string> Grantable);
public interface IGovernanceQueries
{
    Task<GovernanceRolesView> RolesAsync(int page, CancellationToken ct);
    Task<GovernanceAccountView> AccountAsync(Guid id, CancellationToken ct);
    Task<GovernancePage<GovernanceAccountView>> AccountsAsync(int page, CancellationToken ct);
    Task<GovernancePage<GovernanceAuditView>> AuditAsync(int page, CancellationToken ct);
}

// Compatibility with pre-governance local fixtures; after initial provisioning
// every Admin read must have current proof and the requested scope.
public interface IGovernedAdminRead
{
    Task<T> ExecuteAsync<T>(string permission, bool allLearners, Func<Task<T>> operation, CancellationToken ct);
}
