namespace EStudy.Application.Analytics;

public sealed record SealAnalyticsInput(
    Guid ExpectedAccountId,
    Guid CourseVersionId,
    int Year,
    int Month,
    string? Reason
);
