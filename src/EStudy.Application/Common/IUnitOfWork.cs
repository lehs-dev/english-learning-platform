namespace EStudy.Application.Common;

public interface IUnitOfWork
{
    Task CommitAsync(CancellationToken ct);
}
