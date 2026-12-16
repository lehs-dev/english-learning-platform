using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;

namespace EStudy.Application.SelfStudy;

public sealed class StudyVocabularyReviewService(
    IStudyReviewCardSource cards,
    VocabularyReviewService reviews
) : IStudyVocabularyReviews
{
    public async Task<int> RecordAsync(
        Guid learnerId,
        Guid sessionId,
        string itemId,
        RecallRating rating,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var card = await cards.FindSavedAsync(learnerId, itemId, ct);
        if (card is null)
            throw SelfStudyErrors.Invalid("Từ này đã được bỏ lưu.");
        if (card.DueAt > now)
            throw SelfStudyErrors.Invalid(
                "Từ này đã được ôn. Hãy cập nhật danh sách đến hạn."
            );
        var requestKey = StudyReviewIdentity.RequestKey(sessionId, itemId);
        var result = await reviews.ReviewAsync(
            new Actor(learnerId, new HashSet<string>()),
            card.Id,
            new(rating.ToString(), requestKey, card.Revision),
            ct
        );
        return XpGrant
            .Review(result.Id, result.PreviousDueAt, result.ReviewedAt, rating)
            ?.Delta
            ?? 0;
    }
}
