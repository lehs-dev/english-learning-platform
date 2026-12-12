namespace EStudy.Application.Governance;

public sealed record ReportReceipt(
    Guid Id,
    string Kind,
    Guid CourseId,
    string Stage,
    Guid Revision,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt
);
