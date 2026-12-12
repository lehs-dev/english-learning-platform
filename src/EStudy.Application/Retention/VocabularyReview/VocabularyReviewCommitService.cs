using EStudy.Application.Engagement;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

public sealed class VocabularyReviewCommitService(
    IVocabularyReviewPersistence persistence,
    StudyDayService studyDays,
    IStudyDayTransactions transactions
)
{
    public async Task<bool> TryCommitAsync(
        Guid userId,
        Guid id,
        Guid expectedRevision,
        string requestKey,
        string payloadHash,
        ReviewResult result,
        CancellationToken ct
    )
    {
        await using var transaction = !transactions.HasTransaction
            ? await studyDays.BeginAsync(userId, ct)
            : null;
        if (transaction is null)
            await transactions.AcquireAsync(userId, ct);
        var item = await persistence.FindForUpdateAsync(
            userId,
            id,
            expectedRevision,
            ct
        );
        if (item is null)
            return false;

        // Domain owns the transition. The application calculated the result
        // from the same revision; verify it matches before persisting.
        var rating = Enum.Parse<RecallRating>(result.Rating);
        var transition = item.RecordReview(
            rating,
            result.ReviewedAt,
            result.Revision
        );
        if (
            result.LearnerVocabularyId != id
            || transition.Previous.Stage != result.PreviousStage
            || transition.Previous.DueAt != result.PreviousDueAt
            || transition.Next.Stage != result.NextStage
            || transition.Next.DueAt != result.NextDueAt
            || transition.WasDue != result.WasDue
            || transition.PolicyVersion != result.PolicyVersion
            || transition.DueXpEligible != result.DueXpEligible
        )
            throw new InvalidOperationException(
                "Review result does not match the aggregate transition."
            );
        persistence.AddLog(result, requestKey, payloadHash, expectedRevision);
        if (
            XpGrant.Review(
                result.Id,
                transition.Previous.DueAt,
                transition.ReviewedAt,
                rating
            ) is
            { } grant
        )
        {
            persistence.AddGrant(
                userId,
                grant,
                result.Id,
                transition.ReviewedAt
            );
            var day = await studyDays.StageDayAsync(
                userId,
                transition.ReviewedAt,
                ct
            );
            day.QualifyFromDueReview(result.Id, transition.ReviewedAt);
        }
        // Schedule, review log, qualification and XP commit together.
        if (!await persistence.TrySaveAsync(ct))
            return false;
        if (transaction is not null)
            await transaction.CommitAsync(ct);
        return true;
    }
}
