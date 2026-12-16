using EStudy.Application.Common;
using Microsoft.EntityFrameworkCore.Storage;

namespace EStudy.Infrastructure.Persistence.Transactions;

internal sealed class SqlApplicationTransaction(
    IDbContextTransaction transaction
) : IApplicationTransaction
{
    public Task CommitAsync(CancellationToken cancellationToken) =>
        transaction.CommitAsync(cancellationToken);

    public ValueTask DisposeAsync() => transaction.DisposeAsync();
}
