using EStudy.Domain.Governance;

namespace EStudy.Application.Governance;

public interface ICourseReviewRepository
{
    Task<CourseReview?> FindAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    );
    void Add(CourseReview review);
}
