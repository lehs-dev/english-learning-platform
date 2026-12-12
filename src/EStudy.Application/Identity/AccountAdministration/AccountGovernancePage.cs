namespace EStudy.Application.Identity;

public sealed record AccountGovernancePage<T>(
    IReadOnlyList<T> Items,
    int Page,
    bool HasMore
);
