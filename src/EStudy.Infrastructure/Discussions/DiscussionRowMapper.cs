using EStudy.Application.Discussions;
using EStudy.Infrastructure.Persistence.Discussions;

namespace EStudy.Infrastructure.Discussions;

internal static class DiscussionRowMapper
{
    internal static DiscussionCommentSnapshot CommentSnapshot(
        DiscussionCommentRow row
    ) =>
        new(
            row.Id,
            row.CourseVersionId,
            row.LessonId,
            row.AuthorId,
            row.AuthorKind,
            row.ParentId,
            row.Text,
            row.CreatedAt,
            row.EditedAt,
            row.RemovedAt,
            row.Revision
        );

    internal static DiscussionCommentRow CommentRow(
        DiscussionCommentSnapshot snapshot
    ) =>
        new()
        {
            Id = snapshot.Id,
            CourseVersionId = snapshot.CourseVersionId,
            LessonId = snapshot.LessonId,
            AuthorId = snapshot.AuthorId,
            AuthorKind = snapshot.AuthorKind,
            ParentId = snapshot.ParentId,
            Text = snapshot.Text,
            CreatedAt = snapshot.CreatedAt,
            EditedAt = snapshot.EditedAt,
            RemovedAt = snapshot.RemovedAt,
            Revision = snapshot.Revision,
        };

    internal static DiscussionReportSnapshot ReportSnapshot(
        DiscussionReportRow row
    ) =>
        new(
            row.Id,
            row.CommentId,
            row.ReporterId,
            row.Reason,
            row.CreatedAt,
            row.ModeratorId,
            row.InvestigationAt,
            row.InvestigationNote,
            row.ResolvedAt,
            row.HiddenOnResolution,
            row.Resolution,
            row.Revision
        );

    internal static DiscussionReportRow ReportRow(
        DiscussionReportSnapshot snapshot
    ) =>
        new()
        {
            Id = snapshot.Id,
            CommentId = snapshot.CommentId,
            ReporterId = snapshot.ReporterId,
            Reason = snapshot.Reason,
            CreatedAt = snapshot.CreatedAt,
            ModeratorId = snapshot.ModeratorId,
            InvestigationAt = snapshot.InvestigationAt,
            InvestigationNote = snapshot.InvestigationNote,
            ResolvedAt = snapshot.ResolvedAt,
            HiddenOnResolution = snapshot.HiddenOnResolution,
            Resolution = snapshot.Resolution,
            Revision = snapshot.Revision,
        };
}
