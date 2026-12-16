namespace EStudy.Application.Discussions;

public sealed record DiscussionReportSnapshot(
    Guid Id,
    Guid CommentId,
    Guid ReporterId,
    string Reason,
    DateTimeOffset CreatedAt,
    Guid? ModeratorId,
    DateTimeOffset? InvestigationAt,
    string? InvestigationNote,
    DateTimeOffset? ResolvedAt,
    bool? HiddenOnResolution,
    string? Resolution,
    Guid Revision
);
