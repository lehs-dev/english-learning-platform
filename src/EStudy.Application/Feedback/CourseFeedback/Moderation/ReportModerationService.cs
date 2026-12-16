using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

using static FeedbackResponseMapper;
using static FeedbackRules;

public sealed class ReportModerationService(
    IReportRepository reports,
    IFeedbackReportQueries queries,
    AccountGovernanceAuthority authority,
    FeedbackAccess access,
    ReportRemediationService remediation,
    IFeedbackUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    private const int PageSize = 20;

    public async Task<ModerationPage> QueueAsync(
        int page,
        string? stage,
        CancellationToken ct
    )
    {
        Page(page);
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ReadReports,
            false,
            false,
            ct
        );
        ModerationStage? parsed = null;
        if (stage is not null)
        {
            if (
                !Enum.GetNames<ModerationStage>()
                    .Contains(stage, StringComparer.Ordinal)
            )
                throw new UseCaseException(
                    400,
                    "reports.invalid_stage",
                    "Invalid report state."
                );
            parsed = Enum.Parse<ModerationStage>(stage);
        }
        var result = await queries.ReadQueueAsync(
            actor.UserId,
            page,
            PageSize,
            parsed,
            ct
        );
        await tx.CommitAsync(ct);
        return new(
            result.Items.Select(r => Item(r, actor.UserId)).ToArray(),
            result.Total,
            page,
            PageSize
        );
    }

    public async Task<ModerationDetail> DetailAsync(
        Guid id,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.ReadReports,
            false,
            false,
            ct
        );
        var report = await queries.FindScopedAsync(actor.UserId, id, ct)
            ?? throw Missing();
        var assigned = report.AssigneeId == actor.UserId;
        var terminal =
            report.Stage
            is ModerationStage.Resolved
                or ModerationStage.Dismissed;
        var canAssign =
            !terminal && actor.Grants.Contains(Permissions.AssignReports);
        var canInvestigate =
            !terminal
            && assigned
            && actor.Grants.Contains(Permissions.InvestigateReports);
        var canResolve =
            !terminal
            && assigned
            && actor.Grants.Contains(Permissions.ResolveReports);
        var canDismiss =
            !terminal
            && assigned
            && actor.Grants.Contains(Permissions.DismissReports);
        var detail =
            assigned
            && (
                actor.Grants.Contains(Permissions.InvestigateReports)
                || actor.Grants.Contains(Permissions.ResolveReports)
                || actor.Grants.Contains(Permissions.DismissReports)
            );
        var candidates = new List<ModeratorCandidate>();
        if (canAssign)
        {
            var ids = await queries.ReadCandidateIdsAsync(report.CourseId, ct);
            foreach (var candidate in ids)
                if (await access.EligibleAsync(candidate, report, ct))
                    candidates.Add(
                        new(
                            candidate,
                            candidate == actor.UserId
                                ? "Tôi"
                                : "Moderator " + candidate.ToString("D")[..8]
                        )
                    );
        }
        var remediations = canResolve
            ? await remediation.OptionsAsync(report, actor, ct)
            : Array.Empty<DisputeRemediation>();
        await tx.CommitAsync(ct);
        return new(
            Item(report, actor.UserId),
            detail ? report.Reason : null,
            detail ? report.DecisionReason : null,
            detail ? report.Outcome : null,
            candidates,
            canAssign,
            canInvestigate,
            canResolve,
            canDismiss,
            remediations
        );
    }

    public async Task<ModerationItem> DecideAsync(
        Guid id,
        ModerationInput input,
        CancellationToken ct
    )
    {
        if (
            input.Action is null
            || !Enum.GetNames<ModerationAction>()
                .Contains(input.Action, StringComparer.Ordinal)
        )
            throw new UseCaseException(
                400,
                "reports.invalid_action",
                "Invalid moderation action."
            );
        var action = Enum.Parse<ModerationAction>(input.Action);
        var permission = action switch
        {
            ModerationAction.Assign => Permissions.AssignReports,
            ModerationAction.Investigate => Permissions.InvestigateReports,
            ModerationAction.Resolve => Permissions.ResolveReports,
            _ => Permissions.DismissReports,
        };
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(permission, false, true, ct);
        if (!actor.Grants.Contains(Permissions.ReadReports))
            throw AccountGovernanceAuthority.Denied();
        Expect(actor.UserId, input.ExpectedAccountId, input.RequestKey);
        if (!await queries.IsScopedAsync(actor.UserId, id, ct))
            throw Missing();
        var report = await reports.LoadAsync(id, ct);
        if (
            actor.UserId == report.ReporterId
            || action != ModerationAction.Assign
                && report.AssigneeId != actor.UserId
        )
            throw Missing();
        var decision = Domain(() =>
            ModerationDecision.Create(
                action,
                input.ExpectedRevision,
                input.Reason,
                input.Outcome,
                input.AssigneeId
            )
        );
        if (
            input.Remediation is not null
                && (
                    action != ModerationAction.Resolve
                    || input.Remediation
                        is not (
                            "EndRelationship"
                            or "CloseOffering"
                            or "HideProfile"
                            or "SuspendTeacher"
                        )
                    || !input.ExpectedTargetRevision.HasValue
                    || input.ExpectedTargetRevision == Guid.Empty
                )
            || input.Remediation is null
                && input.ExpectedTargetRevision.HasValue
        )
            throw new UseCaseException(
                400,
                "reports.invalid_remediation",
                "Explicit resolution action and target revision required."
            );
        var hash = Hash(
            new
            {
                id,
                input.ExpectedRevision,
                action,
                decision.Reason,
                decision.Outcome,
                decision.AssigneeId,
                input.Remediation,
                input.ExpectedTargetRevision,
            }
        );
        var replay = await reports.FindMutationReplayAsync(
            actor.UserId,
            input.RequestKey,
            ct
        );
        if (replay is not null)
        {
            if (replay.ReportId != id || replay.PayloadHash != hash)
                throw Conflict();
            await tx.CommitAsync(ct);
            return Item(report, actor.UserId);
        }
        if (
            action == ModerationAction.Assign
            && (
                decision.AssigneeId == report.ReporterId
                || !await access.EligibleAsync(
                    decision.AssigneeId!.Value,
                    report,
                    ct
                )
            )
        )
            throw new UseCaseException(
                400,
                "reports.ineligible_assignee",
                "Assignee is not eligible for this course."
            );
        var now = clock.GetUtcNow();
        var previousStage = report.Stage;
        var previousRevision = report.Revision;
        Domain(() =>
        {
            report.Apply(decision, actor.UserId, Guid.NewGuid(), now);
            return true;
        });
        if (input.Remediation is not null)
            await remediation.ApplyAsync(
                report,
                actor,
                input.Remediation,
                input.ExpectedTargetRevision!.Value,
                now,
                ct
            );
        reports.AddMutationReceipt(
            actor.UserId,
            input.RequestKey,
            id,
            hash,
            report.Revision,
            now
        );
        unitOfWork.AddAudit(
            new(
                actor.UserId,
                "reports." + action.ToString().ToLowerInvariant(),
                "Report",
                id,
                now,
                report.Revision,
                new
                {
                    report.CourseId,
                    kind = report.Kind.ToString(),
                    previousStage = previousStage.ToString(),
                    stage = report.Stage.ToString(),
                    previousRevision,
                    revision = report.Revision,
                    report.AssigneeId,
                    requestKey = input.RequestKey,
                    remediation = input.Remediation,
                }
            )
        );
        await unitOfWork.SaveAsync(ct);
        if (input.Remediation == "SuspendTeacher")
            await authority.RequireLastEligibleAsync(ct);
        await tx.CommitAsync(ct);
        return Item(report, actor.UserId);
    }
}
