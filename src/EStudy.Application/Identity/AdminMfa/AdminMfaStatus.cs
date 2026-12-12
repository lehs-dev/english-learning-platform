namespace EStudy.Application.Identity;

public sealed record AdminMfaStatus(
    bool Enrolled,
    bool Verified,
    DateTimeOffset? ExpiresAt,
    bool StepUp
);
