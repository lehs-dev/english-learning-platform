namespace EStudy.Application.Classroom;

public sealed record ClassActivity(
    long LessonId,
    long Id,
    long VersionId,
    DateTime UpdatedAt,
    DateTime? CompletedAt,
    int CursorNo
);
