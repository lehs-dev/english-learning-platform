namespace EStudy.Application.Discussions;

public sealed record ResolveDiscussionReportRequest(
    Guid Revision,
    bool Hide,
    string? Reason
);
