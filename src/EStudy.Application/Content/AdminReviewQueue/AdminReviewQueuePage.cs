namespace EStudy.Application.Content;

public sealed record AdminReviewQueuePage(
    IReadOnlyList<AdminReviewQueueItem> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages
);
