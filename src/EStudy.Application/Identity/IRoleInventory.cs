namespace EStudy.Application.Identity;

public interface IRoleInventory
{
    Task<RoleInventoryPage> ListAsync(
        int page,
        int pageSize,
        CancellationToken ct
    );
}
