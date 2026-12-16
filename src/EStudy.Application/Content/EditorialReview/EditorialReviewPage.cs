namespace EStudy.Application.Content;

public sealed record EditorialReviewPage(
    IReadOnlyList<EditorialReviewItem> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages
);
