using EStudy.Application.Common;

namespace EStudy.Application.Analytics.Administration;

public sealed class AdminAuditFilter
{
    public const int PageSize = 20;
    public string? ActionPrefix { get; }
    public Guid? TargetId { get; }
    public DateTimeOffset? From { get; }
    public DateTimeOffset? Until => From?.AddDays(1);
    public int Page { get; }
    public int Offset => (Page - 1) * PageSize;

    public AdminAuditFilter(
        string? action,
        Guid? targetId,
        DateOnly? day,
        int page
    )
    {
        ActionPrefix = string.IsNullOrWhiteSpace(action) ? null : action.Trim();
        if (ActionPrefix?.Length > 96)
            throw new UseCaseException(
                400,
                "academic.invalid",
                "Tên hành động quá dài."
            );
        if (day?.Year is < 2000 or > 2100)
            throw new UseCaseException(
                400,
                "academic.invalid",
                "Ngày tra cứu nằm ngoài phạm vi hỗ trợ."
            );
        TargetId = targetId;
        From = day.HasValue ? ReportCalendar.Midnight(day.Value) : null;
        Page = Math.Clamp(page, 1, 1000);
    }
}
