namespace EStudy.Infrastructure.Identity;

internal sealed record MfaSessionIdentity(
    Guid UserId,
    Guid SessionId,
    string Stamp,
    DateTimeOffset ExpiresAt
);
