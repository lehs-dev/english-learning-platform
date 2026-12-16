namespace EStudy.Application.Analytics.Teaching;

public sealed record TeacherDashboard(
    TeacherRosterEntry[] Roster,
    int LearnerCount,
    int EnrollmentCount,
    int CompletedCourseEnrollments,
    IEnumerable<StatusCount> EnrollmentStatuses,
    IEnumerable<LevelCount> Levels,
    int ScoredSessions,
    decimal? AverageScore,
    RecentStudyActivity[] RecentActivity,
    bool CanCreateCourses,
    int CourseCount,
    int PublishedCourseCount
);
