namespace EStudy.Application.Analytics.Administration;

public interface IAdminActivityReader
{
    Task<AdminActivityEvents> EventsAsync(
        DateTimeOffset from,
        DateTimeOffset until,
        CancellationToken ct
    );
    Task<AccountStatusCount[]> AccountsAsync(
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<StatusCount[]> CoursesAsync(CancellationToken ct);
    Task<TeacherCourseTotals[]> TeacherCoursesAsync(CancellationToken ct);
}
