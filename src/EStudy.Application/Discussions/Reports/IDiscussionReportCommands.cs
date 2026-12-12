using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public interface IDiscussionReportCommands
{
    Task ReportAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        ReportDiscussionCommentRequest input,
        CancellationToken cancellationToken
    );
    Task ChangeReportWorkflowAsync(
        Actor actor,
        Guid reportId,
        ChangeDiscussionReportWorkflowRequest input,
        CancellationToken cancellationToken
    );
    Task DecideReportAsync(
        Actor actor,
        Guid reportId,
        ResolveDiscussionReportRequest input,
        CancellationToken cancellationToken
    );
}
