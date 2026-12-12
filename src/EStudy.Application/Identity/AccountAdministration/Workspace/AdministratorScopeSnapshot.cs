namespace EStudy.Application.Identity.Administration;

public sealed record AdministratorScopeSnapshot(
    bool ControlledProvisioning,
    IReadOnlyList<string> Roles,
    IReadOnlySet<string> Permissions
);
