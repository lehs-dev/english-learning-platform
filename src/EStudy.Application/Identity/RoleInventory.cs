using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed record RoleInventoryItem(Guid Id, string Name, IReadOnlyList<string> Permissions);
public sealed record RoleInventoryPage(IReadOnlyList<RoleInventoryItem> Items, IReadOnlyList<string> Catalogue, int Page, bool HasMore);

public interface IRoleInventory
{
    Task<RoleInventoryPage> ListAsync(int page, int pageSize, CancellationToken ct);
}

public sealed class RoleInventoryUseCases(IRoleInventory inventory)
{
    public const int PageSize = 50;

    public Task<RoleInventoryPage> ListAsync(Actor actor, int page, CancellationToken ct)
    {
        if (!actor.Has(Permissions.AdminAccess) || !actor.Has(Permissions.ManageRoles))
            throw new UseCaseException(403, "identity.forbidden", "Role management permission required.");
        if (page < 1 || page > int.MaxValue / PageSize)
            throw new UseCaseException(400, "identity.invalid_page", "Invalid page.");
        return inventory.ListAsync(page, PageSize, ct);
    }
}
