namespace EStudy.Application.Analytics.Administration;

public sealed record AdminActivityReport(
    AccountStatusCount[] Accounts,
    StatusCount[] Courses,
    IEnumerable<TeacherCourseTotals> TeacherCourses,
    StudyActivityDay[] Timeline,
    int DistinctLearners
);
