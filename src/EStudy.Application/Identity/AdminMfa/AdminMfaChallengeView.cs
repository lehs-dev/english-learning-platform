namespace EStudy.Application.Identity;

public sealed record AdminMfaChallengeView(
    Guid ChallengeId,
    DateTimeOffset ExpiresAt,
    string? SetupKey
);
