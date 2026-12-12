namespace EStudy.Application.Governance;

public sealed record ModerationInput(
    Guid ExpectedAccountId,
    Guid RequestKey,
    Guid ExpectedRevision,
    string? Action,
    string? Reason,
    string? Outcome,
    Guid? AssigneeId,
    string? Remediation = null,
    Guid? ExpectedTargetRevision = null
);
