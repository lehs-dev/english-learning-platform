namespace EStudy.Application.Governance;

public sealed record OwnReports(
    IReadOnlyList<ReportReceipt> Items,
    int Total,
    int Page,
    int PageSize
);
