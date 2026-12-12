namespace EStudy.Application.Content;

public sealed record PublishedVersionPage(
    Guid AccountId,
    IReadOnlyList<PublishedVersionItem> Items,
    int Page,
    bool HasMore,
    bool CanRestore
);
