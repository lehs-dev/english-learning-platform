using EStudy.Application.Common;

namespace EStudy.Core.Tests.Identity;

internal sealed class AdminMfaTestTransaction(
    Action commit,
    Action rollback,
    Action dispose
) : IApplicationTransaction
{
    private bool committed;

    public Task CommitAsync(CancellationToken ct)
    {
        commit();
        committed = true;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        if (!committed)
            rollback();
        dispose();
        return ValueTask.CompletedTask;
    }
}
