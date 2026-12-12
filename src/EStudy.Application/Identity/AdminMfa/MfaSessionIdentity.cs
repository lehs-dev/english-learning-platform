namespace EStudy.Application.Identity;

public sealed record MfaSessionIdentity(
    Guid UserId,
    Guid SessionId,
    string Stamp,
    DateTimeOffset ExpiresAt
);
