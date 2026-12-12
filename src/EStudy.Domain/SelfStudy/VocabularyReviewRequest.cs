using EStudy.Domain.Retention;

namespace EStudy.Domain.SelfStudy;

public sealed record VocabularyReviewRequest(
    string ItemId,
    RecallRating Rating
);
