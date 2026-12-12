using EStudy.Application.Identity;

namespace EStudy.Application.Identity;

public sealed record CurrentGovernanceActor(
    Guid UserId,
    IReadOnlySet<string> Grants,
    IReadOnlySet<UserManagementScope> Scopes,
    bool StructuralSuperAdmin,
    GovernanceSessionProof Proof
);
