internal sealed record ArchiveRoleRequest(
    Guid ExpectedAccountId,
    string Revision
);
