using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Cards;

public sealed class DeckCard
{
    private DeckCard() { }

    public long DeckId { get; private set; }
    public long CardId { get; private set; }
    public Guid LearnerId { get; private set; }
    public DateTime AddedAt { get; private set; }

    public static DeckCard Link(Deck deck, ReviewCard card, DateTime utc)
    {
        if (deck.LearnerId != card.LearnerId)
            throw new DomainException(
                "cards.owner_mismatch",
                "A card and deck must share an owner."
            );
        if (deck.Id <= 0 || card.Id <= 0 || utc.Kind != DateTimeKind.Utc)
            throw new DomainException(
                "cards.invalid_link",
                "Save the card and deck before linking them."
            );
        return new DeckCard
        {
            DeckId = deck.Id,
            CardId = card.Id,
            LearnerId = deck.LearnerId,
            AddedAt = utc,
        };
    }
}
