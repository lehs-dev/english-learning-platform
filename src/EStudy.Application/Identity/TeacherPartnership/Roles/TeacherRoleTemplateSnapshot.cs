using EStudy.Application.Identity.AccountAdministration.Mutations;

namespace EStudy.Application.Identity.TeacherPartnership;

public sealed record TeacherRoleTemplateSnapshot(
    Guid Id,
    IReadOnlyList<GovernanceRoleClaim> Claims,
    IReadOnlySet<string> GovernedPermissions,
    bool HasActiveGovernanceState,
    bool HasNonTeacherMembers
);
