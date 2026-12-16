namespace EStudy.Infrastructure.Persistence.SelfStudy;

internal sealed class LegacyAssignmentRow
{
    public Guid Id { get; set; }
    public Guid CourseVersionId { get; set; }
    public Guid AuthorId { get; set; }
    public Guid LearnerId { get; set; }
    public string Title { get; set; } = "";
    public string Instructions { get; set; } = "";
    public string ActivityId { get; set; } = "";
    public DateTimeOffset AssignedAt { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public Guid? BatchId { get; set; }
    public Guid? LessonId { get; set; }
    public decimal? PassPercent { get; set; }
    public Guid? Revision { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? Feedback { get; set; }
}
