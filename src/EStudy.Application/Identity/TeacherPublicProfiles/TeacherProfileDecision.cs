namespace EStudy.Application.Identity;

public sealed record TeacherProfileDecision(
    Guid ExpectedAccountId,
    Guid ExpectedRevision,
    string Outcome,
    string? Reason
);
