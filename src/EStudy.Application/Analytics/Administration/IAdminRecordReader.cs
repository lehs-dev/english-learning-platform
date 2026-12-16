namespace EStudy.Application.Analytics.Administration;

public interface IAdminRecordReader
{
    Task<AdminRecordPage<AdminCourseRecord>> CoursesAsync(
        AdminCourseFilter filter,
        CancellationToken ct
    );
    Task<AdminRecordPage<AdminEnrollmentRecord>> EnrollmentsAsync(
        AdminEnrollmentFilter filter,
        CancellationToken ct
    );
}
