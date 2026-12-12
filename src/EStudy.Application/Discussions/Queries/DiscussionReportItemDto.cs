namespace EStudy.Application.Discussions;

public sealed record DiscussionReportItemDto(
    Guid Id,
    Guid CommentId,
    string Reason,
    DateTimeOffset CreatedAt,
    Guid Revision,
    Guid? ModeratorId,
    DateTimeOffset? InvestigationAt,
    string? InvestigationNote,
    DateTimeOffset? ResolvedAt,
    string? Resolution,
    bool? HiddenOnResolution,
    Guid CourseVersionId,
    Guid LessonId,
    string Text,
    DateTimeOffset? RemovedAt
);
