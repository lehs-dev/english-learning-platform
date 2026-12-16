namespace EStudy.Application.Analytics.Teaching;

public sealed record CourseReportRow(
    Guid Id,
    string Title,
    int Number,
    string Status,
    int Enrollments,
    int Completed
);
