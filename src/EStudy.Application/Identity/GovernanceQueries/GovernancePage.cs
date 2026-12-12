namespace EStudy.Application.Identity;

public sealed record GovernancePage<T>(
    IReadOnlyList<T> Items,
    int Page,
    bool HasMore
);
