using EStudy.Application.Common;
using EStudy.Application.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Profiles;

internal sealed class WorkspaceStore(PlatformDbContext db) : IWorkspaceStore
{
    public Task<bool> HasOptedInAsync(Guid actor, CancellationToken ct) =>
        db
            .Database.SqlQuery<int>(
                $"SELECT 1 AS Value FROM app.WorkspaceUsers WHERE UserId={actor}"
            )
            .AnyAsync(ct);

    public async Task ChangeAsync(
        Guid actor,
        string destination,
        byte[] stamp,
        CancellationToken ct
    )
    {
        if (!await HasOptedInAsync(actor, ct))
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT app.WorkspaceUsers(UserId) VALUES({actor})",
                ct
            );
        int changed = await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE app.Profiles SET AccountKind={destination} WHERE UserId={actor} AND Stamp={stamp} AND State='Active' AND AccountKind IN ('Teacher','Learner')",
            ct
        );
        if (changed != 1)
            throw new UseCaseException(
                409,
                "resource.changed",
                "Refresh this workspace."
            );
    }
}
