using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Governance;

namespace EStudy.Application.Governance;

// Only the owning learner receives this DTO; public projection is aggregate-only.
public sealed record OwnCourseReviewDto(Guid Id, Guid CourseId, int Rating, string? Body, Guid Revision, DateTimeOffset UpdatedAt);

public interface ICourseReviewRepository
{
    Task<CourseReview?> FindAsync(Guid userId, Guid courseId, CancellationToken ct);
    void Add(CourseReview review);
}

// Implement on trusted SQL projections: resolve only currently visible
// versions; join the actor's enrollments to ALL versions of the logical course.
public interface ICourseReviewEligibility
{
    Task<Guid?> ResolveVisibleCourseAsync(Guid versionId, CancellationToken ct);
    Task<bool> HasActiveOrCompletedEnrollmentAsync(Guid userId, Guid courseId, CancellationToken ct);
}

// Called by the transactional feedback boundary after current actor, receipt,
// rate, and publication checks. Never exposed as a direct HTTP command.
public sealed class CourseReviewUseCases(ICourseReviewRepository reviews, ICourseReviewEligibility eligibility,
    LearnerOnboarding learners, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<OwnCourseReviewDto> UpsertAsync(Actor? actor, Guid expectedAccountId, Guid versionId,
        int rating, string? body, Guid? expectedRevision, CancellationToken ct)
    {
        if (actor is null || actor.Id == Guid.Empty)
            throw new UseCaseException(401, "auth.unauthenticated", "Authentication required.");
        await learners.RequireEligibleAsync(actor, ct);
        if (expectedAccountId != actor.Id)
            throw new UseCaseException(409, "reviews.account_changed", "Account changed. Reload before saving.");
        var courseId = versionId == Guid.Empty ? null : await eligibility.ResolveVisibleCourseAsync(versionId, ct);
        if (courseId is null || courseId == Guid.Empty)
            throw new UseCaseException(404, "content.not_found", "Course not found.");
        if (!await eligibility.HasActiveOrCompletedEnrollmentAsync(actor.Id, courseId.Value, ct))
            throw new UseCaseException(403, "reviews.enrollment_required", "An eligible enrollment is required.");

        try
        {
            body = CourseReview.Validate(rating, body);
            var review = await reviews.FindAsync(actor.Id, courseId.Value, ct);
            // Same normalized content is safe to replay while it is still current.
            // A delayed different payload cannot silently overwrite a newer revision.
            if (review is not null && review.Matches(rating, body))
                return ToDto(review);
            if (review?.Revision != expectedRevision)
                throw new UseCaseException(409, "reviews.concurrent_update", "Reload the review before saving.");
            if (review is null)
            {
                review = CourseReview.Create(Guid.NewGuid(), actor.Id, courseId.Value, rating, body, Guid.NewGuid(), clock.GetUtcNow(), versionId);
                reviews.Add(review);
            }
            else
                review.ChangeRating(rating, body, Guid.NewGuid(), clock.GetUtcNow());

            await unitOfWork.CommitAsync(ct);
            return ToDto(review);
        }
        catch (DomainException ex) { throw new UseCaseException(400, ex.Code, ex.Message); }
    }

    private static OwnCourseReviewDto ToDto(CourseReview review) =>
        new(review.Id, review.CourseId, review.Rating, review.Body, review.Revision, review.UpdatedAt);
}
