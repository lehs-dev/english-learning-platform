namespace EStudy.Application.Learning;

public sealed record GuidedPage<T>(
    IReadOnlyList<T> Items,
    int Total,
    int Page,
    int PageSize
);
