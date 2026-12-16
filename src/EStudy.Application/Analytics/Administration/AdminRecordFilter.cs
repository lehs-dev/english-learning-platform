using EStudy.Application.Common;

namespace EStudy.Application.Analytics.Administration;

public abstract class AdminRecordFilter
{
    private protected AdminRecordFilter(
        string? query,
        DateOnly? start,
        DateOnly? end,
        int page
    )
    {
        if (
            start?.Year is < 2000 or > 2100
            || end?.Year is < 2000 or > 2100
            || start > end
        )
            throw Invalid("Chọn khoảng ngày hợp lệ từ năm 2000 đến 2100.");
        Search = string.IsNullOrWhiteSpace(query) ? null : query.Trim();
        if (Search?.Length > 160)
            throw Invalid("Từ khóa tối đa 160 ký tự.");
        SearchId = Guid.TryParse(Search, out var id) ? id : null;
        From = start.HasValue ? ReportCalendar.Midnight(start.Value) : null;
        Until = end.HasValue
            ? ReportCalendar.Midnight(end.Value.AddDays(1))
            : null;
        Page = page;
    }

    public string? Search { get; }
    public Guid? SearchId { get; }
    public DateTimeOffset? From { get; }
    public DateTimeOffset? Until { get; }
    public int Page { get; }
    public AdminRecordOrder Order { get; private protected init; }

    private protected static AdminRecordOrder ParseOrder(
        string? sort,
        string error
    ) =>
        sort switch
        {
            null or "" or "latest" => AdminRecordOrder.Latest,
            "earliest" => AdminRecordOrder.Earliest,
            "title" => AdminRecordOrder.Title,
            _ => throw Invalid(error),
        };

    private protected static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);
}
