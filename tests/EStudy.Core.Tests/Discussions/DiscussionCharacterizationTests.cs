using System.Text.Json;
using EStudy.Application.Discussions;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Discussions.DiscussionTestContext;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Discussions;

internal static class DiscussionCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Discussion characterization",
            (
                "Comment retries preserve the original record and recheck lesson access",
                CommentReplay
            ),
            (
                "Comment replay rejects changed content, parent and removed records",
                CommentReplayMismatch
            ),
            (
                "Duplicate inserts roll back before clearing tracking and checking the committed request",
                ConcurrentInsertReplay
            ),
            (
                "Conflicting duplicate insert cannot overwrite the winning comment",
                ConcurrentInsertMismatch
            ),
            (
                "Teacher moderation rechecks revoked permission inside the transaction",
                RevokedModeration
            ),
            (
                "Assigned reports require investigation and dispose failed transactions",
                InvestigationRequired
            ),
            (
                "Moderators cannot take an already assigned report without assignment permission",
                AssignmentDenied
            ),
            (
                "Report resolution updates comment and report together with the same audit shape",
                ResolveAndHide
            ),
            (
                "A failed comment save preserves the previous snapshot",
                FailedSavePreservesComment
            ),
            (
                "Hidden comments retain the public JSON contract with name and text redacted",
                HiddenProjection
            )
        );

    private static async Task CommentReplay()
    {
        var context = new DiscussionTestContext();
        var request = new CreateDiscussionCommentRequest(
            Guid.NewGuid(),
            null,
            " A question "
        );
        await context.Comments.AddAsync(
            Learner,
            context.VersionId,
            context.LessonId,
            request,
            default
        );
        var original = context.Store.Comments[request.RequestId];
        await context.Comments.AddAsync(
            Learner,
            context.VersionId,
            context.LessonId,
            request with
            {
                Text = "A question",
            },
            default
        );
        Equal(original, context.Store.Comments[request.RequestId]);
        Equal(1, context.Store.Writes);
        Equal(4, context.Store.AccessReads);
    }

    private static async Task CommentReplayMismatch()
    {
        var context = new DiscussionTestContext();
        var comment = context.Comment();
        context.Store.Comments.Add(comment.Id, comment);
        foreach (
            var request in new[]
            {
                new CreateDiscussionCommentRequest(
                    comment.Id,
                    null,
                    "Different"
                ),
                new CreateDiscussionCommentRequest(
                    comment.Id,
                    Guid.NewGuid(),
                    comment.Text
                ),
            }
        )
            await UseCaseErrorAsync(409, "academic.discussion_conflict", () =>
                context.Comments.AddAsync(
                    Learner,
                    context.VersionId,
                    context.LessonId,
                    request,
                    default
                )
            );
        context.Store.Comments[comment.Id] = comment with { RemovedAt = Now };
        await UseCaseErrorAsync(409, "academic.discussion_conflict", () =>
            context.Comments.AddAsync(
                Learner,
                context.VersionId,
                context.LessonId,
                new(comment.Id, null, comment.Text),
                default
            )
        );
        Equal(0, context.Store.Writes);
    }

    private static async Task ConcurrentInsertReplay()
    {
        var context = new DiscussionTestContext();
        var winner = context.Comment();
        context.Store.CompetingComment = winner;
        await context.Comments.AddAsync(
            Learner,
            context.VersionId,
            context.LessonId,
            new(winner.Id, null, winner.Text),
            default
        );
        Equal(winner, context.Store.Comments[winner.Id]);
        Equal(1, context.Store.Resets);
        Equal(1, context.Store.PublicationRollbacks);
        Equal(0, context.Store.PublicationCommits);
        var events = context.Store.Events;
        Equal(
            true,
            events.IndexOf("publication.rollback") < events.IndexOf("reset")
        );
        Equal(
            true,
            events.IndexOf("reset") < events.LastIndexOf("comment.read")
        );
    }

    private static async Task ConcurrentInsertMismatch()
    {
        var context = new DiscussionTestContext();
        var winner = context.Comment(text: "Another writer's content");
        context.Store.CompetingComment = winner;
        await UseCaseErrorAsync(409, "academic.discussion_conflict", () =>
            context.Comments.AddAsync(
                Learner,
                context.VersionId,
                context.LessonId,
                new(winner.Id, null, "This request"),
                default
            )
        );
        Equal(winner, context.Store.Comments[winner.Id]);
        Equal(1, context.Store.Resets);
    }

    private static async Task RevokedModeration()
    {
        var context = new DiscussionTestContext(Teacher);
        var comment = context.Comment();
        context.Store.Comments.Add(comment.Id, comment);
        context.Identity.Current = Teacher with
        {
            Permissions = new HashSet<string>(),
        };
        await UseCaseErrorAsync(403, "academic.moderation_forbidden", () =>
            context.Comments.HideAsync(
                Teacher,
                context.VersionId,
                context.LessonId,
                comment.Id,
                new(comment.Revision, "Reason"),
                default
            )
        );
        Equal(comment, context.Store.Comments[comment.Id]);
        Equal(0, context.Store.Writes);
        Equal(0, context.Store.Audits.Count);
        Equal(1, context.Store.PublicationRollbacks);
    }

    private static async Task InvestigationRequired()
    {
        var context = new DiscussionTestContext(Admin);
        var comment = context.Comment();
        var report = context.Report(comment, Admin.Id);
        context.Store.Comments.Add(comment.Id, comment);
        context.Store.Reports.Add(report.Id, report);
        await UseCaseErrorAsync(
            409,
            "academic.report_investigation_required",
            () =>
                context.Reports.DecideReportAsync(
                    Admin,
                    report.Id,
                    new(report.Revision, true, "Reason"),
                    default
                )
        );
        Equal(true, context.Store.ModerationTransaction!.Disposed);
        Equal(false, context.Store.ModerationTransaction.Committed);
        Equal(report, context.Store.Reports[report.Id]);
        Equal(comment, context.Store.Comments[comment.Id]);
        Equal(0, context.Store.Writes);
    }

    private static async Task AssignmentDenied()
    {
        var context = new DiscussionTestContext(Admin);
        var report = context.Report(context.Comment(), Guid.NewGuid());
        context.Store.Reports.Add(report.Id, report);
        await UseCaseErrorAsync(403, "academic.moderation_forbidden", () =>
            context.Reports.ChangeReportWorkflowAsync(
                Admin,
                report.Id,
                new(report.Revision, "assign", Admin.Id, "Reason"),
                default
            )
        );
        Equal(true, context.Store.ModerationTransaction!.Disposed);
        Equal(false, context.Store.ModerationTransaction.Committed);
        Equal(report, context.Store.Reports[report.Id]);
    }

    private static async Task ResolveAndHide()
    {
        var context = new DiscussionTestContext(Admin);
        var comment = context.Comment();
        var report = context.Report(comment, Admin.Id) with
        {
            InvestigationAt = Now.AddMinutes(-1),
        };
        context.Store.Comments.Add(comment.Id, comment);
        context.Store.Reports.Add(report.Id, report);
        await context.Reports.DecideReportAsync(
            Admin,
            report.Id,
            new(report.Revision, true, " Reason "),
            default
        );
        Equal(Now, context.Store.Comments[comment.Id].RemovedAt);
        Equal(comment.Text, context.Store.Comments[comment.Id].Text);
        Equal(comment.EditedAt, context.Store.Comments[comment.Id].EditedAt);
        Equal(Now, context.Store.Reports[report.Id].ResolvedAt);
        Equal("Reason", context.Store.Reports[report.Id].Resolution);
        Equal(true, context.Store.ModerationTransaction!.Committed);
        Equal(true, context.Store.ModerationTransaction.Disposed);
        var audit = context.Store.Audits.Single();
        Equal("discussions.hide", audit.Action);
        Equal(report.Id, audit.CorrelationId);
        Equal(true, audit.Details["visibleBefore"]);
        Equal(false, audit.Details["visibleAfter"]);
    }

    private static async Task FailedSavePreservesComment()
    {
        var context = new DiscussionTestContext();
        var comment = context.Comment();
        context.Store.Comments.Add(comment.Id, comment);
        context.Store.RejectSave = true;
        await UseCaseErrorAsync(409, "academic.discussion_conflict", () =>
            context.Comments.ChangeAsync(
                Learner,
                context.VersionId,
                context.LessonId,
                comment.Id,
                new(comment.Revision, "Edited", false),
                default
            )
        );
        Equal(comment, context.Store.Comments[comment.Id]);
        Equal(0, context.Store.PublicationCommits);
        Equal(1, context.Store.PublicationRollbacks);
    }

    private static async Task HiddenProjection()
    {
        var context = new DiscussionTestContext();
        var comment = context.Comment() with { RemovedAt = Now };
        context.Store.Comments.Add(comment.Id, comment);
        context.Store.AuthorNames[Learner.Id] = "Learner name";
        var page = await context.Queries.ThreadsAsync(
            Learner,
            context.VersionId,
            context.LessonId,
            0,
            default
        );
        using var json = JsonDocument.Parse(
            JsonSerializer.Serialize(
                page,
                new JsonSerializerOptions(JsonSerializerDefaults.Web)
            )
        );
        var projected = json
            .RootElement.GetProperty("items")[0]
            .GetProperty("comment");
        Equal(1, json.RootElement.GetProperty("page").GetInt32());
        Equal(JsonValueKind.Null, projected.GetProperty("name").ValueKind);
        Equal("", projected.GetProperty("text").GetString());
        Equal("Learner", projected.GetProperty("authorKind").GetString());
        Equal(true, projected.GetProperty("own").GetBoolean());
    }
}
