namespace EStudy.Application.Identity.Profiles;

// Server-side identity for a signed/protected session. Never bind this record from a request body.
public sealed record PlatformTicket(Guid UserId, string SecurityStamp);
