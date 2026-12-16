using EStudy.Application.Analytics.Teaching;

namespace EStudy.Core.Tests.Analytics;

internal sealed class InMemoryTeacherReport(
    ReportCourse[] courses,
    ReportLesson[] lessons,
    TeacherReportFacts facts
) : ITeacherReportReader
{
    internal Guid CatalogTeacher { get; private set; }
    internal Guid ReportTeacher { get; private set; }
    internal TeacherReportFilter? Filter { get; private set; }

    public Task<(ReportCourse[] Courses, ReportLesson[] Lessons)> CatalogAsync(
        Guid teacher,
        CancellationToken ct
    )
    {
        CatalogTeacher = teacher;
        return Task.FromResult((courses, lessons));
    }

    public Task<TeacherReportFacts> ReadAsync(
        Guid teacher,
        TeacherReportFilter filter,
        CancellationToken ct
    )
    {
        ReportTeacher = teacher;
        Filter = filter;
        return Task.FromResult(facts);
    }
}
