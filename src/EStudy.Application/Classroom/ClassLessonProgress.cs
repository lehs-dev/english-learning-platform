namespace EStudy.Application.Classroom;

public sealed record ClassLessonProgress(
    long LessonId,
    long VersionId,
    string Title,
    int SortNo,
    Guid? SectionKey,
    string? SectionTitle,
    int? SectionSortNo,
    DateTime? FirstCompletedAt,
    long? LastAttemptId,
    long? LastVersionId,
    int? CursorNo,
    DateTime? LastActivityAt
);
