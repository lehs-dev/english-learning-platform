namespace EStudy.Application.Identity;

public sealed record GovernedMembershipResult(
    Guid RoleId,
    string RoleRevision,
    Guid UserId,
    long AuthorizationEpoch
);
