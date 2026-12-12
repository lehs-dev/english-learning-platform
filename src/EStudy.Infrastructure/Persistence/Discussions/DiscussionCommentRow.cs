namespace EStudy.Infrastructure.Persistence.Discussions;

internal sealed class DiscussionCommentRow
{
    public Guid Id { get; init; }
    public Guid CourseVersionId { get; init; }
    public Guid LessonId { get; init; }
    public Guid AuthorId { get; init; }
    public string AuthorKind { get; init; } = "";
    public Guid? ParentId { get; init; }
    public string Text { get; set; } = "";
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? EditedAt { get; set; }
    public DateTimeOffset? RemovedAt { get; set; }
    public Guid Revision { get; set; }
}
