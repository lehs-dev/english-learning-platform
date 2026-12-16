internal sealed record ChangeRoleMembershipRequest(
    Guid ExpectedAccountId,
    Guid RoleId,
    string RoleRevision,
    long ExpectedEpoch,
    bool Assign
);
