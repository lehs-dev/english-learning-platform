using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

public interface ICourseFeedbackRatingStore
{
    Task<RatingAggregate?> ReadRatingAsync(
        Guid versionId,
        CancellationToken ct
    );
    Task<LearnerCourseReview?> FindOwnRatingAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    );
    Task<CourseRatingReplay?> FindReplayAsync(
        Guid userId,
        Guid requestKey,
        CancellationToken ct
    );
    Task<LearnerCourseReview> ReadReplayRatingAsync(
        Guid reviewId,
        Guid userId,
        Guid courseId,
        CancellationToken ct
    );
    Task<int> CountRecentAsync(
        Guid userId,
        DateTimeOffset since,
        CancellationToken ct
    );
    Task<Guid?> FindRevisionAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    );
    void AddReceipt(
        Guid userId,
        Guid requestKey,
        Guid courseId,
        Guid reviewId,
        string hash,
        DateTimeOffset now
    );
}
