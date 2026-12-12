namespace EStudy.Application.Discussions;

public sealed record DiscussionCommentSnapshot(
    Guid Id,
    Guid CourseVersionId,
    Guid LessonId,
    Guid AuthorId,
    string AuthorKind,
    Guid? ParentId,
    string Text,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    DateTimeOffset? RemovedAt,
    Guid Revision
);
