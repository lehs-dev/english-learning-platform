using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record EditorialReviewFilter(
    PublicationStatus? Status,
    int Page,
    int PageSize,
    string? Search = null
);
