namespace EStudy.Application.Identity;

public sealed record RoleInventoryPage(
    IReadOnlyList<RoleInventoryItem> Items,
    IReadOnlyList<string> Catalogue,
    int Page,
    bool HasMore
);
