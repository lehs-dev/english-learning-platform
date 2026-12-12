namespace EStudy.Application.Identity.Access;

public sealed record IdentityCredentialSnapshot(
    Guid Id,
    string? Email,
    bool EmailConfirmed,
    bool HasPassword,
    string? SecurityStamp
);
