namespace EStudy.Application.Discussions;

public interface IDiscussionAccessStore
{
    Task<Guid?> FindAuthoredCourseAsync(
        Guid teacherId,
        Guid versionId,
        Guid lessonId,
        CancellationToken cancellationToken
    );
    Task<Guid?> FindEnrolledCourseAsync(
        Guid learnerId,
        Guid versionId,
        Guid lessonId,
        CancellationToken cancellationToken
    );
}
