using EStudy.Application.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Profiles;

internal sealed class AdminInvitations(PlatformDbContext db) : IAdminInvitations
{
    public Task<List<AdminInvitation>> PendingAsync(CancellationToken ct) =>
        db
            .Database.SqlQueryRaw<AdminInvitation>(
                "SELECT * FROM app.AdminInvitations WHERE ExpiresAt>SYSUTCDATETIME() ORDER BY Id DESC"
            )
            .ToListAsync(ct);

    public async Task RemoveAsync(long id, CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE app.AdminInvitations WHERE Id={id}",
            ct
        );

    public async Task SaveAsync(AdminInvitation x, CancellationToken ct) =>
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT app.AdminInvitations(Inviter,Email,Handle,DisplayName,GroupId,GroupStamp,Digest,ExpiresAt) VALUES({x.Inviter},{x.Email},{x.Handle},{x.DisplayName},{x.GroupId},{x.GroupStamp},{x.Digest},{x.ExpiresAt})",
            ct
        );

    public Task<bool> HasManagerAsync(CancellationToken ct) =>
        db
            .Database.SqlQueryRaw<Guid>(
                "SELECT UserId AS Value FROM app.vRolePermissions WHERE PermissionCode IN ('admin.access','accounts.manage','roles.manage') GROUP BY UserId HAVING COUNT(DISTINCT PermissionCode)=3"
            )
            .AnyAsync(ct);
}
