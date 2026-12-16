namespace EStudy.Application.Analytics.Teaching;

public interface ITeacherDashboardReader
{
    Task<TeacherRosterEntry[]> RosterAsync(Guid teacher, CancellationToken ct);
    Task<LevelCount[]> LevelsAsync(Guid[] learners, CancellationToken ct);
    Task<StudyActivity[]> RecentAsync(
        Guid teacher,
        DateTimeOffset since,
        CancellationToken ct
    );
    Task<(int Total, int Published)> CourseCountsAsync(
        Guid teacher,
        CancellationToken ct
    );
}
