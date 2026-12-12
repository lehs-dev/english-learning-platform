namespace EStudy.Application.Content;

public interface IStudioCourseQueries
{
    Task<IReadOnlyList<CourseDto>> OwnAsync(
        Guid authorId,
        CancellationToken ct
    );
    Task<IReadOnlyList<CourseDto>> PendingAsync(CancellationToken ct);
}
