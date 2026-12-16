namespace EStudy.Application.Analytics.Administration;

public interface IAdminDashboardReader
{
    Task<AdminAccountRow[]> AccountsAsync(
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<TeacherApplicationRow[]> ApplicationsAsync(CancellationToken ct);
    Task<StudyActivity[]> ActivityAsync(
        DateTimeOffset since,
        CancellationToken ct
    );
    Task<string[]> CourseStatusesAsync(CancellationToken ct);
    Task<bool> GovernanceInitializedAsync(CancellationToken ct);
    Task<(int Enrollments, int SelfStudy, int Courses)> CountsAsync(
        CancellationToken ct
    );
}
