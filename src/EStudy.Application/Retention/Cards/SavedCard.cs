namespace EStudy.Application.Retention.Cards;

public sealed record SavedCard(
    long Id,
    long DeckId,
    long? WordId,
    string English,
    string Vietnamese,
    short Stage,
    DateTime DueAt,
    bool IsPaused,
    bool IsLastCopy,
    byte[] Stamp
);
