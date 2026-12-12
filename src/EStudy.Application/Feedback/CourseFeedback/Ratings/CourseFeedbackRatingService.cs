using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.Feedback;

using static FeedbackResponseMapper;
using static FeedbackRules;

public sealed class CourseFeedbackRatingService(
    ICourseFeedbackRatingStore ratings,
    ICourseRatingEligibility eligibility,
    CourseRatingService reviews,
    FeedbackAccess access,
    IFeedbackUnitOfWork unitOfWork,
    TimeProvider clock
)
{
    public async Task<RatingAggregate> RatingAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        return await ratings.ReadRatingAsync(versionId, ct) ?? throw Missing();
    }

    public async Task<CourseFeedbackView> OwnAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await access.ActorAsync(false, ct);
        var courseId = await access.LockVisibleAsync(versionId, ct);
        var own = await ratings.FindOwnRatingAsync(actor.Id, courseId, ct);
        var canReview = await eligibility.HasActiveOrCompletedEnrollmentAsync(
            actor.Id,
            courseId,
            ct
        );
        var rating = await RatingAsync(versionId, ct);
        await tx.CommitAsync(ct);
        return new(
            courseId,
            canReview,
            own is null ? null : ReviewDto(own),
            rating
        );
    }

    public async Task<OwnCourseRatingResponse> ReviewAsync(
        Guid versionId,
        ReviewInput input,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await access.ActorAsync(false, ct);
        Expect(actor.Id, input.ExpectedAccountId, input.RequestKey);
        await unitOfWork.AcquireStudyDayAsync(actor.Id, ct);
        var courseId = await access.LockVisibleAsync(versionId, ct);
        if (
            !await eligibility.HasActiveOrCompletedEnrollmentAsync(
                actor.Id,
                courseId,
                ct
            )
        )
            throw new UseCaseException(
                403,
                "reviews.enrollment_required",
                "An eligible enrollment is required."
            );
        var body = Domain(() =>
            LearnerCourseReview.Validate(input.Rating, input.Body)
        );
        var hash = Hash(
            new
            {
                courseId,
                input.ExpectedRevision,
                input.Rating,
                body,
            }
        );
        var replay = await ratings.FindReplayAsync(
            actor.Id,
            input.RequestKey,
            ct
        );
        if (replay is not null)
        {
            if (replay.CourseId != courseId || replay.PayloadHash != hash)
                throw Conflict();
            var current = await ratings.ReadReplayRatingAsync(
                replay.ReviewId,
                actor.Id,
                courseId,
                ct
            );
            await tx.CommitAsync(ct);
            return ReviewDto(current);
        }
        var now = clock.GetUtcNow();
        if (
            await ratings.CountRecentAsync(actor.Id, now.AddMinutes(-10), ct)
            >= 10
        )
            throw Limited();
        var currentRevision = await ratings.FindRevisionAsync(
            actor.Id,
            courseId,
            ct
        );
        if (currentRevision != input.ExpectedRevision)
            throw new UseCaseException(
                409,
                "reviews.concurrent_update",
                "Reload the review before saving."
            );
        var result = await reviews.UpsertAsync(
            actor,
            input.ExpectedAccountId,
            versionId,
            input.Rating,
            body,
            input.ExpectedRevision,
            ct
        );
        ratings.AddReceipt(
            actor.Id,
            input.RequestKey,
            courseId,
            result.Id,
            hash,
            now
        );
        unitOfWork.AddAudit(
            new(
                actor.Id,
                "reviews.save",
                "CourseReview",
                result.Id,
                now,
                result.Revision,
                new { courseId, input.RequestKey }
            )
        );
        await unitOfWork.SaveAsync(ct);
        await tx.CommitAsync(ct);
        return result;
    }
}
