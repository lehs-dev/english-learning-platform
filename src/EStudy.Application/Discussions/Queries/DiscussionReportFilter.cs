namespace EStudy.Application.Discussions;

public sealed record DiscussionReportFilter(
    Guid ModeratorId,
    bool CanAssign,
    DiscussionReportStatusFilter Status,
    DiscussionReportScopeFilter Scope
);
