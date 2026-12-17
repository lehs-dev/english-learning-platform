namespace EStudy.Application.Engagement;

// Called after saving the attempt or review, under the learner lock in the caller's transaction.
public interface IStudyAwards
{
    Task<int> AwardCompletionAsync(
        Guid learnerId,
        long attemptId,
        bool perfect,
        DateTime utc,
        CancellationToken ct
    );
    Task<int> AwardReviewAsync(
        Guid learnerId,
        long reviewId,
        DateTime utc,
        CancellationToken ct
    );
}
