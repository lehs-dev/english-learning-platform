namespace EStudy.Application.Engagement;

public sealed record ModerationView(
    Guid LearnerId,
    IReadOnlyList<ModerationGrant> Grants,
    Guid? CurrentEventId,
    bool Excluded,
    int Page,
    bool HasMore
);
