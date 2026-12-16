namespace EStudy.Application.Identity.Accounts;

public sealed record AccountAccessSnapshot(
    Guid UserId,
    string AccountKind,
    string ActivationState,
    bool IsSuspended,
    Guid Revision
);
