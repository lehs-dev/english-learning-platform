using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Mutations;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

using static FeedbackRules;

public sealed class ReportRemediationService(
    IReportRemediationStore store,
    IFeedbackUnitOfWork unitOfWork,
    GovernedSuspensionService suspensionService
)
{
    internal async Task<DisputeRemediation[]> OptionsAsync(
        ReportCase report,
        CurrentGovernanceActor actor,
        CancellationToken ct
    )
    {
        if (
            report.RelationshipId is not Guid rid
            || report.Kind != ReportTargetKind.GuidedRelationship
        )
            return [];
        var relation = await store.FindRelationshipAsync(
            rid,
            report.TargetVersionId,
            false,
            ct
        );
        if (relation is null)
            return [];
        var options = new List<DisputeRemediation>();
        if (relation.EndedAt == null)
            options.Add(new("EndRelationship", relation.Revision));
        var offering = await store.FindOfferingAsync(
            relation,
            report.CourseId,
            false,
            ct
        );
        if (offering?.IsOpen == true)
            options.Add(new("CloseOffering", offering.Revision));
        // Global profile/account changes additionally require the independent
        // Teacher-wide authority, not merely one course case.
        if (
            actor.Scopes.Contains(UserManagementScope.AllTeachers)
            && actor.Grants.Contains(Permissions.TeacherProfileReview)
        )
        {
            var profile = await store.FindProfileAsync(
                relation.TeacherId,
                false,
                ct
            );
            if (
                profile is not null
                && (
                    profile.VisibleEpoch.HasValue
                    || profile.Status == TeacherProfileStatus.Pending
                )
            )
                options.Add(new("HideProfile", profile.Revision));
        }
        if (
            actor.Scopes.Contains(UserManagementScope.AllTeachers)
            && actor.Grants.Contains(Permissions.SuspendUsers)
        )
        {
            var state = await store.FindActiveTeacherAsync(
                relation.TeacherId,
                ct
            );
            if (
                state is not null
                && !(await store.ReadGrantsAsync(state.UserId, ct)).Contains(
                    Permissions.AdminAccess
                )
            )
                options.Add(new("SuspendTeacher", state.Revision));
        }
        return options.ToArray();
    }

    internal async Task ApplyAsync(
        ReportCase report,
        CurrentGovernanceActor actor,
        string action,
        Guid expected,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var options = await OptionsAsync(report, actor, ct);
        if (!options.Any(x => x.Action == action))
            throw Missing();
        if (
            !options.Any(x =>
                x.Action == action && x.TargetRevision == expected
            )
        )
            throw new UseCaseException(
                409,
                "reports.target_changed",
                "Remediation target changed. Refresh the case."
            );
        var relation = await store.FindRelationshipAsync(
            report.RelationshipId!.Value,
            report.TargetVersionId,
            true,
            ct
        )
            ?? throw new InvalidOperationException(
                "Expected relationship is missing."
            );
        await unitOfWork.AcquireStudyDayAsync(relation.LearnerId, ct);
        await unitOfWork.AcquirePublicationAsync(
            report.CourseId,
            PublicationLock.Shared,
            ct
        );
        var next = Guid.NewGuid();
        Guid target;
        string type;
        switch (action)
        {
            case "EndRelationship":
                Domain(() =>
                {
                    relation.EndForDispute(expected, next, now);
                    return true;
                });
                target = relation.Id;
                type = "LearningRelationship";
                break;
            case "CloseOffering":
                var offering = await store.FindOfferingAsync(
                    relation,
                    report.CourseId,
                    true,
                    ct
                )
                    ?? throw new InvalidOperationException(
                        "Expected offering is missing."
                    );
                Domain(() =>
                {
                    offering.Change(expected, next, offering.Capacity, false);
                    return true;
                });
                target = offering.Id;
                type = "TeacherOffering";
                break;
            case "HideProfile":
                var profile = await store.FindProfileAsync(
                    relation.TeacherId,
                    true,
                    ct
                )
                    ?? throw new InvalidOperationException(
                        "Expected profile is missing."
                    );
                Domain(() =>
                {
                    profile.Hide(expected, next);
                    return true;
                });
                target = profile.Id;
                type = "TeacherPublicProfile";
                break;
            case "SuspendTeacher":
                // Do not copy private dispute details into a broadly visible
                // account field. The exact reason is on the assigned case.
                var suspension = await suspensionService.StageAsync(
                    actor,
                    relation.TeacherId,
                    expected,
                    true,
                    "Guided dispute moderation decision",
                    ct
                );
                next = suspension.Revision;
                target = relation.TeacherId;
                type = "Account";
                break;
            default:
                throw Missing();
        }
        unitOfWork.AddAudit(
            new(
                actor.UserId,
                "reports.remediation." + action,
                type,
                target,
                now,
                next,
                new
                {
                    reportId = report.Id,
                    report.CourseId,
                    expectedRevision = expected,
                    revision = next,
                }
            )
        );
    }
}
