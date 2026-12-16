namespace EStudy.Application.Identity.AccountAdministration.Queries;

public sealed record AccountGovernanceReadScope(
    bool IncludeAdministrators,
    bool IncludeLearners,
    bool IncludeTeachers
)
{
    public static AccountGovernanceReadScope For(
        CurrentGovernanceActor actor
    ) =>
        new(
            actor.StructuralSuperAdmin,
            actor.Scopes.Contains(UserManagementScope.AllLearners),
            actor.Scopes.Contains(UserManagementScope.AllTeachers)
        );
}
