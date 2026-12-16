using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Discussions;

public static class DiscussionReportPolicy
{
    public static void RequireOpenRevision(
        DiscussionReportSnapshot report,
        Guid expectedRevision
    )
    {
        if (report.Revision != expectedRevision || report.ResolvedAt.HasValue)
            throw DiscussionErrors.Conflict();
    }

    public static void RequireAssignmentPermission(
        Actor moderator,
        Guid candidateId,
        Guid? formerModeratorId
    )
    {
        if (
            !moderator.Has(Permissions.AssignRoles)
            && (candidateId != moderator.Id || formerModeratorId.HasValue)
        )
            throw DiscussionErrors.ModerationDenied();
    }

    public static void RequireResolutionPermission(
        DiscussionReportSnapshot report,
        Guid moderatorId
    )
    {
        if (report.ModeratorId is not Guid assignedModerator)
            return;
        if (assignedModerator != moderatorId)
            throw DiscussionErrors.ModerationDenied();
        if (!report.InvestigationAt.HasValue)
            throw new UseCaseException(
                409,
                "academic.report_investigation_required",
                "Ghi nhận điều tra trước khi xử lý báo cáo."
            );
    }
}
