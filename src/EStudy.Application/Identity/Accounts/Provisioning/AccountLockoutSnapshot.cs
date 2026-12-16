namespace EStudy.Application.Identity.Accounts.Provisioning;

public sealed record AccountLockoutSnapshot(
    DateTimeOffset? LockoutEnd,
    int FailedAttempts
);
