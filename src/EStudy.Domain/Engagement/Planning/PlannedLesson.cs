namespace EStudy.Domain.Engagement.Planning;

public sealed record PlannedLesson(
    long PathId,
    long GroupId,
    long LessonId,
    short Minutes,
    short? DayHint
);
