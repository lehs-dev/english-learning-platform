namespace EStudy.Application.Analytics.Teaching;

public sealed record ReportCourse(
    Guid Id,
    string Title,
    int Number,
    string Status
);
