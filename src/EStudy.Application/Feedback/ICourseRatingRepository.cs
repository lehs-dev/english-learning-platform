using EStudy.Domain.Feedback;

namespace EStudy.Application.Feedback;

public interface ICourseRatingRepository
{
    Task<LearnerCourseReview?> FindAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    );
    void Add(LearnerCourseReview review);
}
