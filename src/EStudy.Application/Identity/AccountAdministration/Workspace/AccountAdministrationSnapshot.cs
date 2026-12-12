namespace EStudy.Application.Identity.Administration;

public sealed record AccountAdministrationSnapshot(
    Guid UserId,
    string AccountKind,
    string ActivationState,
    bool IsSuspended,
    Guid Revision
);
