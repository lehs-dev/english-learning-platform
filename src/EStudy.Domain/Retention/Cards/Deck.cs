using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Cards;

public sealed class Deck
{
    private Deck() { }

    public long Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public string Title { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }

    public static Deck Create(Guid learnerId, string title, DateTime utc)
    {
        if (learnerId == Guid.Empty || utc.Kind != DateTimeKind.Utc)
            throw new DomainException(
                "cards.invalid_deck",
                "A deck needs an owner and a UTC creation time."
            );
        var deck = new Deck { LearnerId = learnerId, CreatedAt = utc };
        deck.Rename(title);
        return deck;
    }

    public void Rename(string title)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 120)
            throw new DomainException(
                "cards.invalid_title",
                "The deck title must contain 1 to 120 characters."
            );
        Title = title.Trim();
    }
}
