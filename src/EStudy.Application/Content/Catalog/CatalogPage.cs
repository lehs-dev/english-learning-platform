namespace EStudy.Application.Content;

public sealed record CatalogPage(
    IReadOnlyList<CatalogItem> Items,
    int Total,
    int Page,
    int PageSize,
    int TotalPages
);
