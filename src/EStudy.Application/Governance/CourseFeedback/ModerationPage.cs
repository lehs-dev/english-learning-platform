namespace EStudy.Application.Governance;

public sealed record ModerationPage(
    IReadOnlyList<ModerationItem> Items,
    int Total,
    int Page,
    int PageSize
);
