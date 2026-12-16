using EStudy.Application.Common;
using EStudy.Application.SelfStudy;

namespace EStudy.Core.Tests.Shared;

internal sealed class TestApplicationTransaction(Action commit, Action rollback)
    : IApplicationTransaction
{
    internal bool Committed { get; private set; }
    internal bool Disposed { get; private set; }

    public Task CommitAsync(CancellationToken ct)
    {
        Committed = true;
        commit();
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        if (!Committed)
            rollback();
        Disposed = true;
        return ValueTask.CompletedTask;
    }
}
