using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed record AdminReviewQueueFilter(
    PublicationStatus? Status,
    int Page,
    int PageSize,
    string? Search = null
);
