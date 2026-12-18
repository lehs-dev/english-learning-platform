using EStudy.Application.Common;

namespace EStudy.Infrastructure.Persistence.Platform;

// The outer platform command owns commit, rollback and clearing the change tracker.
internal sealed class JoinedTransaction : IApplicationTransaction
{
    public Task CommitAsync(CancellationToken ct) => Task.CompletedTask;

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
