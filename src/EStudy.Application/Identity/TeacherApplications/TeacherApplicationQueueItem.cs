namespace EStudy.Application.Identity;

public sealed record TeacherApplicationQueueItem(
    Guid Id,
    DateTimeOffset SubmittedAt
);
