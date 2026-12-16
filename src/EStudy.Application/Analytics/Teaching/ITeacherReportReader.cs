namespace EStudy.Application.Analytics.Teaching;

public interface ITeacherReportReader
{
    Task<(ReportCourse[] Courses, ReportLesson[] Lessons)> CatalogAsync(
        Guid teacher,
        CancellationToken ct
    );
    Task<TeacherReportFacts> ReadAsync(
        Guid teacher,
        TeacherReportFilter filter,
        CancellationToken ct
    );
}
