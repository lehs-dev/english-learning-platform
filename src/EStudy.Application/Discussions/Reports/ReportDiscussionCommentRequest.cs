namespace EStudy.Application.Discussions;

public sealed record ReportDiscussionCommentRequest(
    Guid RequestId,
    string? Reason
);
