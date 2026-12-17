using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Cards;

public sealed class ReviewCard
{
    private ReviewCard() { }

    public long Id { get; private set; }
    public Guid LearnerId { get; private set; }
    public long? SenseId { get; private set; }
    public string? CustomEn { get; private set; }
    public string? CustomVi { get; private set; }
    public short Stage { get; private set; }
    public DateTime DueAt { get; private set; }
    public DateTime? LastReviewedAt { get; private set; }
    public bool IsPaused { get; private set; }
    public DateTime AddedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static ReviewCard ForSense(
        Guid learnerId,
        long senseId,
        DateTime utc
    )
    {
        if (senseId <= 0)
            throw new DomainException(
                "cards.invalid_sense",
                "A dictionary sense is required."
            );
        var card = Create(learnerId, utc);
        card.SenseId = senseId;
        return card;
    }

    public static ReviewCard Custom(
        Guid learnerId,
        string english,
        string vietnamese,
        DateTime utc
    )
    {
        if (
            string.IsNullOrWhiteSpace(english)
            || english.Trim().Length > 140
            || string.IsNullOrWhiteSpace(vietnamese)
            || vietnamese.Trim().Length > 350
        )
            throw new DomainException(
                "cards.invalid_text",
                "Provide an English word and a Vietnamese meaning within the length limits."
            );
        var card = Create(learnerId, utc);
        card.CustomEn = english.Trim();
        card.CustomVi = vietnamese.Trim();
        return card;
    }

    private static ReviewCard Create(Guid learnerId, DateTime utc)
    {
        if (learnerId == Guid.Empty || utc.Kind != DateTimeKind.Utc)
            throw new DomainException(
                "cards.invalid_card",
                "A card needs an owner and a UTC creation time."
            );
        return new ReviewCard
        {
            LearnerId = learnerId,
            AddedAt = utc,
            DueAt = utc,
        };
    }

    public void SetPaused(bool paused) => IsPaused = paused;

    public ReviewTransition Review(RecallRating rating, DateTime utc)
    {
        if (IsPaused)
            throw new DomainException(
                "review.suspended",
                "Vocabulary item is suspended."
            );
        if (utc.Kind != DateTimeKind.Utc || utc < (LastReviewedAt ?? AddedAt))
            throw new DomainException(
                "review.invalid_time",
                "The review must follow the last card activity."
            );
        var schedule = new ReviewSchedule(
            Stage,
            DateTime.SpecifyKind(DueAt, DateTimeKind.Utc)
        );
        var change = schedule.Review(rating, utc);
        Stage = checked((short)change.Next.Stage);
        DueAt = change.Next.DueAt.UtcDateTime;
        LastReviewedAt = utc;
        return change;
    }
}
