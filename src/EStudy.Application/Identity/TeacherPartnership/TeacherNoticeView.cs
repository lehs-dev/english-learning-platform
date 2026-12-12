namespace EStudy.Application.Identity;

public sealed record TeacherNoticeView(
    Guid Id,
    string Kind,
    DateTimeOffset OccurredAt
);
