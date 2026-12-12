namespace EStudy.Application.Analytics;

public sealed record TeacherAnalyticsPage(
    IReadOnlyList<TeacherAnalyticsVersion> Items,
    int Page,
    bool HasMore
);
