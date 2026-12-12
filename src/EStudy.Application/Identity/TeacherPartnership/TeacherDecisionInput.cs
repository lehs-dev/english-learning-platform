namespace EStudy.Application.Identity;

public sealed record TeacherDecisionInput(
    Guid ExpectedAccountId,
    Guid ExpectedRevision,
    Guid RequestId,
    string? Reason
);
