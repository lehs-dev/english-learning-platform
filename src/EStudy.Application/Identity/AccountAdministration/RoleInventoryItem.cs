namespace EStudy.Application.Identity;

public sealed record RoleInventoryItem(
    Guid Id,
    string Name,
    IReadOnlyList<string> Permissions
);
