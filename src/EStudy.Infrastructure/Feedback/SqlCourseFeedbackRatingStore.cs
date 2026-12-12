using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Feedback;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Feedback;

internal sealed class SqlCourseFeedbackRatingStore(
    StudyDbContext db,
    CourseRatingStore eligibility
) : ICourseFeedbackRatingStore
{
    public async Task<RatingAggregate?> ReadRatingAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        // Visibility and the aggregate are evaluated in one SQL projection.
        var result = await eligibility
            .Visible.Where(version => version.Id == versionId)
            .Select(version => new
            {
                Count = db.Set<LearnerCourseReview>()
                    .Count(review => review.CourseId == version.CourseId),
                Average = db.Set<LearnerCourseReview>()
                    .Where(review => review.CourseId == version.CourseId)
                    .Average(review => (decimal?)review.Rating),
            })
            .SingleOrDefaultAsync(ct);
        return result is null
            ? null
            : new(
                result.Count,
                result.Average.HasValue
                    ? decimal.Round(result.Average.Value, 2)
                    : null
            );
    }

    public Task<LearnerCourseReview?> FindOwnRatingAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<LearnerCourseReview>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                review =>
                    review.UserId == userId && review.CourseId == courseId,
                ct
            );

    public Task<CourseRatingReplay?> FindReplayAsync(
        Guid userId,
        Guid requestKey,
        CancellationToken ct
    ) =>
        db.Set<CourseRatingReceipt>()
            .AsNoTracking()
            .Where(receipt =>
                receipt.UserId == userId && receipt.RequestKey == requestKey
            )
            .Select(receipt => new CourseRatingReplay(
                receipt.CourseId,
                receipt.ReviewId,
                receipt.PayloadHash
            ))
            .SingleOrDefaultAsync(ct);

    public Task<LearnerCourseReview> ReadReplayRatingAsync(
        Guid reviewId,
        Guid userId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<LearnerCourseReview>()
            .AsNoTracking()
            .SingleAsync(
                review =>
                    review.Id == reviewId
                    && review.UserId == userId
                    && review.CourseId == courseId,
                ct
            );

    public Task<int> CountRecentAsync(
        Guid userId,
        DateTimeOffset since,
        CancellationToken ct
    ) =>
        db.Set<CourseRatingReceipt>()
            .CountAsync(
                receipt =>
                    receipt.UserId == userId && receipt.CreatedAt > since,
                ct
            );

    public Task<Guid?> FindRevisionAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    ) =>
        db.Set<LearnerCourseReview>()
            .Where(review =>
                review.UserId == userId && review.CourseId == courseId
            )
            .Select(review => (Guid?)review.Revision)
            .SingleOrDefaultAsync(ct);

    public void AddReceipt(
        Guid userId,
        Guid requestKey,
        Guid courseId,
        Guid reviewId,
        string hash,
        DateTimeOffset now
    ) =>
        db.Set<CourseRatingReceipt>()
            .Add(new(userId, requestKey, courseId, reviewId, hash, now));
}
