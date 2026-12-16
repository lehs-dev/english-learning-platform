using EStudy.Application.Common;

namespace EStudy.Application.Analytics.Administration;

public sealed class AdminActivityService(
    IAdminActivityReader reader,
    TimeProvider clock
)
{
    public async Task<AdminActivityReport> ReadAsync(
        int days,
        CancellationToken ct
    )
    {
        if (days is not (7 or 30))
            throw new UseCaseException(
                400,
                "academic.analytics_window",
                "Chọn khoảng 7 hoặc 30 ngày."
            );
        var now = clock.GetUtcNow();
        var today = ReportCalendar.LocalDay(now);
        var first = today.AddDays(1 - days);
        var from = ReportCalendar.Midnight(first);
        var until = ReportCalendar.Midnight(today.AddDays(1));

        var events = await reader.EventsAsync(from, until, ct);
        return new AdminActivityReport(
            await reader.AccountsAsync(now, ct),
            await reader.CoursesAsync(ct),
            await reader.TeacherCoursesAsync(ct),
            events.Timeline(first, days),
            events.Enrollments.Select(row => row.UserId).Distinct().Count()
        );
    }
}
