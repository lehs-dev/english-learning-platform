namespace EStudy.Application.Feedback;

public sealed record ModerationDetail(
    ModerationItem Item,
    string? Reason,
    string? DecisionReason,
    string? Outcome,
    IReadOnlyList<ModeratorCandidate> Candidates,
    bool CanAssign,
    bool CanInvestigate,
    bool CanResolve,
    bool CanDismiss,
    IReadOnlyList<DisputeRemediation> Remediations
);
