namespace EStudy.Application.Identity;

public sealed record GovernedSuspensionResult(
    Guid UserId,
    Guid Revision,
    bool Suspended,
    long AuthorizationEpoch
);
