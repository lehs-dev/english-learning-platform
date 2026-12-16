namespace EStudy.Application.Analytics.Administration;

public sealed record TeacherCourseTotals(
    Guid Id,
    string? Teacher,
    int Courses,
    int Versions,
    int Published
);
