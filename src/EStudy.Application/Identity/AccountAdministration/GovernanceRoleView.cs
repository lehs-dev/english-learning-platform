namespace EStudy.Application.Identity;

public sealed record GovernanceRoleView(
    Guid Id,
    string Name,
    string Revision,
    bool Archived,
    bool Editable,
    IReadOnlyList<string> Permissions
);
