namespace EStudy.Application.Retention.Cards;

public sealed record ReviewCardProjection(
    long Id,
    long? SenseId,
    string English,
    string Vietnamese,
    short Stage,
    DateTime DueAt,
    bool IsPaused,
    byte[] Stamp
);
