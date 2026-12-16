namespace EStudy.Application.Feedback;

public sealed record ReportInput(
    Guid ExpectedAccountId,
    Guid RequestKey,
    string? Reason
);
