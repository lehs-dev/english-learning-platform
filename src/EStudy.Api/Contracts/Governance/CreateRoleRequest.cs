using EStudy.Application.Identity.Administration;

internal sealed record CreateRoleRequest(
    Guid ExpectedAccountId,
    string Name,
    IReadOnlyList<string> Permissions,
    string? Revision
);
