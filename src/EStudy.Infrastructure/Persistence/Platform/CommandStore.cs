using EStudy.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal sealed class CommandStore(PlatformDbContext db) : ICommandStore
{
    public Task<CommandReceipt?> LoadAsync(
        Guid actor,
        Guid key,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<CommandReceipt>(
                $"SELECT Fingerprint,StatusCode,Body FROM app.CommandReceipts WHERE Actor={actor} AND RequestId={key}"
            )
            .SingleOrDefaultAsync(ct);

    public Task SaveAsync(
        Guid actor,
        Guid key,
        CommandReceipt r,
        CancellationToken ct
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT app.CommandReceipts(Actor,RequestId,Fingerprint,StatusCode,Body) VALUES({actor},{key},{r.Fingerprint},{r.StatusCode},{r.Body})",
            ct
        );

    public Task<DeviceLease?> DeviceAsync(Guid actor, CancellationToken ct) =>
        db
            .Database.SqlQuery<DeviceLease>(
                $"SELECT Browser,LeaseId,ExpiresAt FROM study.DeviceLeases WHERE LearnerId={actor}"
            )
            .SingleOrDefaultAsync(ct);

    public async Task ReplaceAsync(
        Guid actor,
        DeviceLease? lease,
        CancellationToken ct
    )
    {
        if (
            lease != null
            && await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE study.DeviceLeases SET ExpiresAt={lease.ExpiresAt} WHERE LearnerId={actor} AND Browser={lease.Browser} AND LeaseId={lease.LeaseId}",
                ct
            ) == 1
        )
            return;
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"DELETE FROM study.DeviceLeases WHERE LearnerId={actor}",
            ct
        );
        if (lease != null)
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT study.DeviceLeases(LearnerId,Browser,LeaseId,ExpiresAt) VALUES({actor},{lease.Browser},{lease.LeaseId},{lease.ExpiresAt})",
                ct
            );
    }
}
