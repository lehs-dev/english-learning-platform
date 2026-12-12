namespace EStudy.Application.Identity;

public sealed record GovernanceAccountView(
    Guid Id,
    string Kind,
    string Activation,
    bool Suspended,
    Guid Revision,
    long Epoch,
    IReadOnlyList<Guid> RoleIds
);
