namespace EStudy.Application.Identity.AccountAdministration.Queries;

public sealed record GovernanceReadResult<T>(
    IReadOnlyList<T> Items,
    bool HasMore
);
