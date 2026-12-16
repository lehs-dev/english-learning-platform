namespace EStudy.Application.Discussions;

public sealed record DiscussionInboxItemDto(
    Guid Id,
    Guid CourseVersionId,
    Guid LessonId,
    string CourseTitle,
    string LessonTitle,
    string Text,
    DateTimeOffset CreatedAt
);
