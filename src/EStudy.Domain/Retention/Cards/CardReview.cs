using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Cards;

public sealed class CardReview
{
    private CardReview() { }

    public long Id { get; private set; }
    public long CardId { get; private set; }
    public Guid RequestId { get; private set; }
    public string Rating { get; private set; } = null!;
    public DateTime ReviewedAt { get; private set; }
    public short OldStage { get; private set; }
    public short NewStage { get; private set; }
    public DateTime OldDueAt { get; private set; }
    public DateTime NextDueAt { get; private set; }
    public string Algorithm { get; private set; } = null!;

    public static CardReview Record(
        long cardId,
        Guid requestId,
        ReviewTransition change
    )
    {
        if (cardId <= 0 || requestId == Guid.Empty)
            throw new DomainException(
                "review.invalid_identity",
                "A saved card and a request ID are required."
            );
        return new CardReview
        {
            CardId = cardId,
            RequestId = requestId,
            Rating = change.Rating.ToString(),
            ReviewedAt = change.ReviewedAt.UtcDateTime,
            OldStage = checked((short)change.Previous.Stage),
            NewStage = checked((short)change.Next.Stage),
            OldDueAt = change.Previous.DueAt.UtcDateTime,
            NextDueAt = change.Next.DueAt.UtcDateTime,
            Algorithm = change.PolicyVersion,
        };
    }
}
