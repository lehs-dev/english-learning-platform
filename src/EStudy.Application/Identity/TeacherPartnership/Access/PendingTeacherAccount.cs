namespace EStudy.Application.Identity.TeacherPartnership;

public sealed record PendingTeacherAccount(
    Guid Id,
    Guid LearnerId,
    Guid RoleId,
    string UserName,
    string? DisplayName,
    DateTimeOffset CreatedAt
);
