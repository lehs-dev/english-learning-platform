using EStudy.Domain.Retention.Cards;

namespace EStudy.Application.Retention.Cards;

public sealed record CardReviewResult(CardReview Review, int Points);
