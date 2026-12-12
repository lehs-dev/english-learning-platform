namespace EStudy.Application.Media;

public interface IMediaSessionIdentity
{
    MediaSessionIdentity? ReadCurrent();
    Task<string?> ReadSecurityStampAsync(Guid userId, CancellationToken ct);
}
