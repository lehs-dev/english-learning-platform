namespace EStudy.Application.Common;

public interface IApplicationTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken ct);
}
