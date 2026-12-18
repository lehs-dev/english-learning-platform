namespace EStudy.Application.Identity.Profiles;

public sealed record AdminInvitation(
    long Id,
    Guid Inviter,
    string Email,
    string Handle,
    string DisplayName,
    long GroupId,
    byte[] GroupStamp,
    string Digest,
    DateTime ExpiresAt
);
