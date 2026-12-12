namespace EStudy.Application.Learning;

public interface ISessionQueries
{
    Task<Guid?> FindOwnedVersionIdAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken ct
    );
}
