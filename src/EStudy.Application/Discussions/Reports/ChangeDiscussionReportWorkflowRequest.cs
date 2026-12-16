namespace EStudy.Application.Discussions;

public sealed record ChangeDiscussionReportWorkflowRequest(
    Guid Revision,
    string? Action,
    Guid? ModeratorId,
    string? Reason
);
