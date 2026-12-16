namespace EStudy.Application.Identity;

public sealed record SessionIdentity(Guid UserId, string SecurityStamp);
