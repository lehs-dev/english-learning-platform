using EStudy.Application.Common;

namespace EStudy.Application.Identity;

public sealed class RoleInventoryUseCases(IRoleInventory inventory)
{
    public const int PageSize = 50;

    public Task<RoleInventoryPage> ListAsync(
        Actor actor,
        int page,
        CancellationToken ct
    )
    {
        if (
            !actor.Has(Permissions.AdminAccess)
            || !actor.Has(Permissions.ManageRoles)
        )
            throw new UseCaseException(
                403,
                "identity.forbidden",
                "Role management permission required."
            );
        if (page < 1 || page > int.MaxValue / PageSize)
            throw new UseCaseException(
                400,
                "identity.invalid_page",
                "Invalid page."
            );
        return inventory.ListAsync(page, PageSize, ct);
    }
}
