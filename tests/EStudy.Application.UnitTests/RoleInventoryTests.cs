using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.UnitTests;

public sealed class RoleInventoryTests
{
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task RequiresBothCurrentPermissions(bool admin, bool manage)
    {
        var store = new Store();
        var permissions = new HashSet<string>();
        if (admin)
            permissions.Add(Permissions.AdminAccess);
        if (manage)
            permissions.Add(Permissions.ManageRoles);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            new RoleInventoryUseCases(store).ListAsync(new Actor(Guid.NewGuid(), permissions), 1, default));
        Assert.Equal(403, ex.Status);
        Assert.Equal(0, store.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public async Task RejectsInvalidPageWithoutQuery(int page)
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            new RoleInventoryUseCases(store).ListAsync(Manager(), page, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal(0, store.Calls);
    }

    [Fact]
    public async Task AuthorizedReadUsesBoundedPage()
    {
        var store = new Store();
        var result = await new RoleInventoryUseCases(store).ListAsync(Manager(), 2, default);
        Assert.Equal(2, result.Page);
        Assert.Equal(50, store.PageSize);
        Assert.Equal(1, store.Calls);
    }

    private static Actor Manager() => new(Guid.NewGuid(), new HashSet<string> { Permissions.AdminAccess, Permissions.ManageRoles });

    private sealed class Store : IRoleInventory
    {
        public int Calls { get; private set; }
        public int PageSize { get; private set; }
        public Task<RoleInventoryPage> ListAsync(int page, int pageSize, CancellationToken ct)
        {
            Calls++;
            PageSize = pageSize;
            return Task.FromResult(new RoleInventoryPage([], Permissions.All, page, false));
        }
    }
}
