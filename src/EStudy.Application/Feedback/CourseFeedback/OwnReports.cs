namespace EStudy.Application.Feedback;

public sealed record OwnReports(
    IReadOnlyList<ReportReceipt> Items,
    int Total,
    int Page,
    int PageSize
);
