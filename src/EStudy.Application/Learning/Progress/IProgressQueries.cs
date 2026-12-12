namespace EStudy.Application.Learning;

// The adapter MUST filter ownership before paging, read without tracking, and
// fetch at most pageSize + 1 rows. For enrollment-scoped reads, null means
// missing OR foreign enrollment (never an empty page for a foreign enrollment).
public interface IProgressQueries
{
    Task<IReadOnlyList<ProgressEnrollmentDto>> EnrollmentsAsync(
        Guid userId,
        int offset,
        int take,
        CancellationToken ct
    );
    Task<CourseProgressSummary?> CourseSummaryAsync(
        Guid userId,
        Guid enrollmentId,
        CancellationToken ct
    );
    Task<IReadOnlyList<ProgressLessonDto>?> LessonsAsync(
        Guid userId,
        Guid enrollmentId,
        int offset,
        int take,
        CancellationToken ct
    );
    Task<IReadOnlyList<ProgressActivityDto>?> ActivityAsync(
        Guid userId,
        Guid enrollmentId,
        int offset,
        int take,
        CancellationToken ct
    );
}
