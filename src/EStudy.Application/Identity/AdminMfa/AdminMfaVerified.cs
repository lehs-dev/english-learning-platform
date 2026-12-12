namespace EStudy.Application.Identity;

public sealed record AdminMfaVerified(
    AdminMfaStatus Status,
    IReadOnlyList<string>? RecoveryCodes
);
