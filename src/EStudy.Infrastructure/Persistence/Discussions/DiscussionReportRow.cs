namespace EStudy.Infrastructure.Persistence.Discussions;

internal sealed class DiscussionReportRow
{
    public Guid Id { get; init; }
    public Guid CommentId { get; init; }
    public Guid ReporterId { get; init; }
    public string Reason { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; }
    public Guid? ModeratorId { get; set; }
    public DateTimeOffset? InvestigationAt { get; set; }
    public string? InvestigationNote { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public bool? HiddenOnResolution { get; set; }
    public string? Resolution { get; set; }
    public Guid Revision { get; set; }
}
