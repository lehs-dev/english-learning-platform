namespace EStudy.Application.Governance;

public sealed record ReportInput(
    Guid ExpectedAccountId,
    Guid RequestKey,
    string? Reason
);
