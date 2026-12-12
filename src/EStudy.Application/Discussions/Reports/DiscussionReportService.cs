using EStudy.Application.Content;
using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public sealed class DiscussionReportService(
    IDiscussionCommentStore comments,
    IDiscussionReportStore reports,
    IDiscussionUnitOfWork unitOfWork,
    DiscussionAccessService access,
    ICoursePublications publications,
    TimeProvider clock
) : IDiscussionReportCommands
{
    public async Task ReportAsync(
        Actor actor,
        Guid versionId,
        Guid lessonId,
        Guid commentId,
        ReportDiscussionCommentRequest input,
        CancellationToken cancellationToken
    )
    {
        var reason = DiscussionErrors.RequiredText(input.Reason, 500);
        if (input.RequestId == Guid.Empty)
            throw DiscussionErrors.Invalid("Thiếu mã yêu cầu báo cáo.");
        var courseId = await access.RequireLessonAccessAsync(
            actor,
            versionId,
            lessonId,
            cancellationToken
        );
        try
        {
            await publications.InTransactionAsync(
                courseId,
                PublicationLock.Shared,
                async () =>
                {
                    await access.RequireLessonAccessAsync(
                        actor,
                        versionId,
                        lessonId,
                        cancellationToken
                    );
                    if (
                        !await comments.IsReportableAsync(
                            versionId,
                            lessonId,
                            commentId,
                            actor.Id,
                            cancellationToken
                        )
                    )
                        throw DiscussionErrors.Missing();
                    if (
                        await reports.ExistsAsync(
                            commentId,
                            actor.Id,
                            cancellationToken
                        )
                    )
                        return true;
                    var now = clock.GetUtcNow();
                    reports.Add(
                        new(
                            input.RequestId,
                            commentId,
                            actor.Id,
                            reason,
                            now,
                            null,
                            null,
                            null,
                            null,
                            null,
                            null,
                            Guid.NewGuid()
                        )
                    );
                    unitOfWork.AddAudit(
                        new(
                            actor.Id,
                            "discussions.report",
                            "DiscussionComment",
                            commentId,
                            now,
                            input.RequestId,
                            new Dictionary<string, object?>
                            {
                                ["reason"] = reason,
                            }
                        )
                    );
                    await unitOfWork.SaveNewAsync(cancellationToken);
                    return true;
                },
                cancellationToken
            );
        }
        catch (DuplicateDiscussionWriteException)
        {
            unitOfWork.ResetAfterFailedWrite();
            if (
                !await reports.ExistsAsync(
                    commentId,
                    actor.Id,
                    cancellationToken
                )
            )
                throw DiscussionErrors.Conflict();
        }
    }

    public async Task ChangeReportWorkflowAsync(
        Actor actor,
        Guid reportId,
        ChangeDiscussionReportWorkflowRequest input,
        CancellationToken cancellationToken
    )
    {
        var reason = DiscussionErrors.RequiredText(input.Reason, 500);
        await using var transaction = await unitOfWork.BeginModerationAsync(
            cancellationToken
        );
        var current = await access.RequireModeratorAsync(
            actor.Id,
            cancellationToken
        );
        var report = await reports.FindAsync(reportId, cancellationToken)
            ?? throw DiscussionErrors.Missing();
        DiscussionReportPolicy.RequireOpenRevision(report, input.Revision);
        var formerModerator = report.ModeratorId;
        var wasInvestigating = report.InvestigationAt.HasValue;
        var now = clock.GetUtcNow();
        switch (input.Action)
        {
            case "assign" when input.ModeratorId is Guid candidate:
                DiscussionReportPolicy.RequireAssignmentPermission(
                    current,
                    candidate,
                    formerModerator
                );
                await access.RequireModeratorAsync(
                    candidate,
                    cancellationToken
                );
                if (candidate == formerModerator)
                    throw DiscussionErrors.Conflict();
                report = report with
                {
                    ModeratorId = candidate,
                    InvestigationAt = null,
                    InvestigationNote = null,
                };
                break;
            case "investigate":
                if (report.ModeratorId != current.Id)
                    throw DiscussionErrors.ModerationDenied();
                report = report with
                {
                    InvestigationAt = now,
                    InvestigationNote = reason,
                };
                break;
            default:
                throw DiscussionErrors.Invalid(
                    "Chọn phân công hoặc ghi nhận điều tra."
                );
        }
        report = report with { Revision = Guid.NewGuid() };
        reports.Update(report, input.Revision);
        unitOfWork.AddAudit(
            new(
                current.Id,
                "discussions.report." + input.Action,
                "DiscussionReport",
                reportId,
                now,
                report.Revision,
                new Dictionary<string, object?>
                {
                    ["reason"] = reason,
                    ["moderatorBefore"] = formerModerator,
                    ["moderatorAfter"] = report.ModeratorId,
                    ["investigatingBefore"] = wasInvestigating,
                    ["investigatingAfter"] = report.InvestigationAt.HasValue,
                }
            )
        );
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DecideReportAsync(
        Actor actor,
        Guid reportId,
        ResolveDiscussionReportRequest input,
        CancellationToken cancellationToken
    )
    {
        var reason = DiscussionErrors.RequiredText(input.Reason, 500);
        await using var transaction = await unitOfWork.BeginModerationAsync(
            cancellationToken
        );
        var current = await access.RequireModeratorAsync(
            actor.Id,
            cancellationToken
        );
        var report = await reports.FindAsync(reportId, cancellationToken)
            ?? throw DiscussionErrors.Missing();
        DiscussionReportPolicy.RequireOpenRevision(report, input.Revision);
        DiscussionReportPolicy.RequireResolutionPermission(report, current.Id);
        var comment = await comments.FindAsync(
            report.CommentId,
            cancellationToken
        )
            ?? throw new InvalidOperationException(
                "The reported comment no longer exists."
            );
        var now = clock.GetUtcNow();
        reports.Update(
            report with
            {
                Resolution = reason,
                ResolvedAt = now,
                ModeratorId = report.ModeratorId ?? current.Id,
                HiddenOnResolution = input.Hide,
                Revision = Guid.NewGuid(),
            },
            input.Revision
        );
        var wasVisible = !comment.RemovedAt.HasValue;
        if (input.Hide && wasVisible)
        {
            var previousRevision = comment.Revision;
            comment = comment with
            {
                RemovedAt = now,
                Revision = Guid.NewGuid(),
            };
            comments.Update(comment, previousRevision);
        }
        unitOfWork.AddAudit(
            new(
                actor.Id,
                input.Hide ? "discussions.hide" : "discussions.dismiss_report",
                "DiscussionComment",
                comment.Id,
                now,
                report.Id,
                new Dictionary<string, object?>
                {
                    ["reason"] = reason,
                    ["visibleBefore"] = wasVisible,
                    ["visibleAfter"] = !comment.RemovedAt.HasValue,
                }
            )
        );
        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
