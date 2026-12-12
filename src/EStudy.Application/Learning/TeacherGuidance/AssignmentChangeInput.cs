namespace EStudy.Application.Learning;

public sealed record AssignmentChangeInput(
    Guid ExpectedAccountId,
    Guid ExpectedRevision,
    string? Text
);
