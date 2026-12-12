namespace EStudy.Application.Learning;

public sealed record ProgressPage<T>(
    Guid AccountId,
    int Page,
    int PageSize,
    bool HasMore,
    IReadOnlyList<T> Items
);
