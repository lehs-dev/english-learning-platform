namespace EStudy.Application.Engagement;

public sealed record ModerationGrant(
    Guid Id,
    string Kind,
    int Delta,
    DateTimeOffset OccurredAt,
    bool Reversed
);
