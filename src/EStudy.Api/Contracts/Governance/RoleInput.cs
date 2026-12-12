internal sealed record RoleInput(
    Guid ExpectedAccountId,
    string Name,
    IReadOnlyList<string> Permissions,
    string? Revision
);
