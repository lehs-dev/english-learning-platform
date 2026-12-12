namespace EStudy.Application.Feedback;

// Implement on trusted SQL projections: resolve only currently visible
// versions; join the actor's enrollments to ALL versions of the logical course.
public interface ICourseRatingEligibility
{
    Task<Guid?> ResolveVisibleCourseAsync(Guid versionId, CancellationToken ct);
    Task<bool> HasActiveOrCompletedEnrollmentAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    );
}
