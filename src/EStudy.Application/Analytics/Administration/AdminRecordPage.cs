namespace EStudy.Application.Analytics.Administration;

public sealed record AdminRecordPage<T>(
    T[] Items,
    int Page,
    int PageSize,
    int Total,
    int TotalPages
);
