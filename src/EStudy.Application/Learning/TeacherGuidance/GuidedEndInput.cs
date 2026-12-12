namespace EStudy.Application.Learning;

public sealed record GuidedEndInput(
    Guid ExpectedAccountId,
    Guid ExpectedRevision,
    string? Reason
);
