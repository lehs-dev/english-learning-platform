using EStudy.Application.Identity;

namespace EStudy.Infrastructure.Identity;

internal sealed record CurrentGovernanceActor(
    Guid UserId,
    IReadOnlySet<string> Grants,
    IReadOnlySet<UserManagementScope> Scopes,
    bool StructuralSuperAdmin,
    GovernanceSessionProof Proof
);
