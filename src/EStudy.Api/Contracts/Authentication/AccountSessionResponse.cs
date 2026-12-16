internal sealed record AccountSessionResponse(
    Guid Id,
    IReadOnlySet<string> Permissions,
    string AccountKind
);
