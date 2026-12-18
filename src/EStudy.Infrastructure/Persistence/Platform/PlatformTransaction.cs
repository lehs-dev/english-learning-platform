using EStudy.Application.Common;
using Microsoft.EntityFrameworkCore.Storage;

namespace EStudy.Infrastructure.Persistence.Platform;

internal sealed class PlatformTransaction(
    PlatformDbContext db,
    IDbContextTransaction transaction
) : IApplicationTransaction
{
    public Task CommitAsync(CancellationToken ct) =>
        transaction.CommitAsync(ct);

    public async ValueTask DisposeAsync()
    {
        try
        {
            await transaction.DisposeAsync();
        }
        finally
        {
            // Trigger side effects and rolled-back generated keys must never leak into the next command.
            db.ChangeTracker.Clear();
        }
    }
}
