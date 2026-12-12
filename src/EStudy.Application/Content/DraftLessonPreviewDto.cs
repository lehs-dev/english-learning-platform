namespace EStudy.Application.Content;

public sealed record DraftLessonPreviewDto(
    Guid CourseVersionId,
    Guid LessonId,
    Guid Revision,
    string Title,
    IReadOnlyList<ActivityViewDto> Activities
);
