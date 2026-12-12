namespace EStudy.Application.Learning;

public sealed record ScoringPolicyPage(
    ScoringPolicyView Active,
    IReadOnlyList<ScoringPolicyView> Items,
    int Page,
    bool HasMore
);
