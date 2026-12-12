namespace EStudy.Application.Learning;

// A separate narrow media read port avoids restoring the obsolete full-session query.
public interface IVideoSessionQueries
{
    Task<VideoSessionPin?> GetAsync(
        Guid sessionId,
        Guid actorId,
        CancellationToken ct
    );
}
