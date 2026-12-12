using EStudy.Domain.Common;

namespace EStudy.Domain.Governance;

public sealed class ModerationDecision
{
    private ModerationDecision(
        ModerationAction action,
        Guid expectedRevision,
        string reason,
        string? outcome,
        Guid? assigneeId
    )
    {
        Action = action;
        ExpectedRevision = expectedRevision;
        Reason = reason;
        Outcome = outcome;
        AssigneeId = assigneeId;
    }

    public ModerationAction Action { get; }
    public Guid ExpectedRevision { get; }
    public string Reason { get; }
    public string? Outcome { get; }
    public Guid? AssigneeId { get; }

    public static ModerationDecision Create(
        ModerationAction action,
        Guid expectedRevision,
        string? reason,
        string? outcome,
        Guid? assigneeId
    )
    {
        if (!Enum.IsDefined(action) || expectedRevision == Guid.Empty)
            throw new DomainException(
                "reports.invalid_decision",
                "Action and revision are required."
            );

        var normalizedReason = RequiredText(reason, "reports.reason_required");
        var terminal =
            action is ModerationAction.Resolve or ModerationAction.Dismiss;
        var normalizedOutcome = terminal
            ? RequiredText(outcome, "reports.outcome_required")
            : null;
        if (!terminal && outcome is not null)
            throw new DomainException(
                "reports.invalid_decision",
                "Outcome is only valid for a terminal decision."
            );
        if (
            action == ModerationAction.Assign
                ? assigneeId is null || assigneeId == Guid.Empty
                : assigneeId is not null
        )
            throw new DomainException(
                "reports.invalid_assignee",
                "An assignee is required only for assignment."
            );

        return new ModerationDecision(
            action,
            expectedRevision,
            normalizedReason,
            normalizedOutcome,
            assigneeId
        );
    }

    // Pure transition calculation; the shared aggregate must own application
    // of this result and revision. No IO, implicit clock, or partial mutation.
    public ModerationStage NextStage(
        ModerationStage current,
        Guid currentRevision
    )
    {
        if (
            currentRevision == Guid.Empty
            || currentRevision != ExpectedRevision
        )
            throw new DomainException(
                "reports.concurrent_update",
                "Refresh the report and retry."
            );
        if (current is ModerationStage.Resolved or ModerationStage.Dismissed)
            throw new DomainException(
                "reports.terminal_state",
                "A terminal report cannot be changed."
            );

        return (current, Action) switch
        {
            (
                ModerationStage.Open
                    or ModerationStage.Assigned,
                ModerationAction.Assign
            ) => ModerationStage.Assigned,
            (ModerationStage.Assigned, ModerationAction.Investigate) =>
                ModerationStage.Assigned,
            (ModerationStage.Assigned, ModerationAction.Resolve) =>
                ModerationStage.Resolved,
            (ModerationStage.Assigned, ModerationAction.Dismiss) =>
                ModerationStage.Dismissed,
            _ => throw new DomainException(
                "reports.invalid_transition",
                "This action is not valid for the current report state."
            ),
        };
    }

    private static string RequiredText(string? value, string missingCode)
    {
        var text = value?.Trim();
        if (string.IsNullOrWhiteSpace(text))
            throw new DomainException(
                missingCode,
                "Decision text is required."
            );
        if (text.Length > 2000)
            throw new DomainException(
                "reports.invalid_text",
                "Decision text must not exceed 2000 characters."
            );
        return text;
    }
}
