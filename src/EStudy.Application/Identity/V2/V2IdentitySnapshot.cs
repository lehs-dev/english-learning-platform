namespace EStudy.Application.Identity.V2;

public sealed record V2IdentitySnapshot(
    Guid UserId,
    string Handle,
    string PublicCode,
    string DisplayName,
    string? AvatarUrl,
    string AccountKind,
    string AccountState,
    bool EmailVerified,
    bool Onboarded,
    byte[] Stamp,
    string SecurityStamp,
    IReadOnlySet<string> Permissions
);
