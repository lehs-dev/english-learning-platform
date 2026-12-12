internal sealed record MembershipInput(
    Guid ExpectedAccountId,
    Guid RoleId,
    string RoleRevision,
    long ExpectedEpoch,
    bool Assign
);
