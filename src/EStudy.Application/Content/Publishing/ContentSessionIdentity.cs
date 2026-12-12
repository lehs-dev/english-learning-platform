namespace EStudy.Application.Content;

public sealed record ContentSessionIdentity(Guid UserId, string SecurityStamp);
