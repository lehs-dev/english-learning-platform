namespace EStudy.Application.Governance;

public sealed record ReviewInput(
    Guid ExpectedAccountId,
    Guid RequestKey,
    Guid? ExpectedRevision,
    int Rating,
    string? Body
);
