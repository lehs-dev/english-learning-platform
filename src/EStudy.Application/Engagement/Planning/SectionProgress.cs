namespace EStudy.Application.Engagement.Planning;

public sealed record SectionProgress(
    Guid SectionKey,
    int LessonCount,
    int CompletedCount
);
