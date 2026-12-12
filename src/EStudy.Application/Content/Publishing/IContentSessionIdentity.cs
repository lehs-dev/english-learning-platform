namespace EStudy.Application.Content;

public interface IContentSessionIdentity
{
    ContentSessionIdentity? ReadCurrent();
    Task<string?> ReadSecurityStampAsync(Guid userId, CancellationToken ct);
}
