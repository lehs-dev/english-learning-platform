internal sealed record OriginalLesson(
    long LessonId,
    long VersionId,
    long TopicId,
    long UnitId,
    string? ErrorPattern
);
