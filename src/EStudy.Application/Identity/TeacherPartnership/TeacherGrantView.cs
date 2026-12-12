namespace EStudy.Application.Identity;

public sealed record TeacherGrantView(Guid GrantId, DateTimeOffset ExpiresAt);
