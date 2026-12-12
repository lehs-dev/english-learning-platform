namespace EStudy.Application.Identity;

public sealed record AdminMfaVerifyInput(
    Guid ChallengeId,
    string Code,
    string? Method,
    string? OldCode,
    string? OldMethod,
    Guid ExpectedAccountId
);
