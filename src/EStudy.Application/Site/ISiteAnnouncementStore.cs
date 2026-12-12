using EStudy.Application.Common;

namespace EStudy.Application.Site;

public interface ISiteAnnouncementStore
{
    Task<IApplicationTransaction> BeginAsync(
        CancellationToken cancellationToken
    );
    Task<string> ReadAsync(CancellationToken cancellationToken);
    Task WriteAsync(
        Guid authorId,
        string announcement,
        string previousAnnouncement,
        DateTimeOffset now,
        CancellationToken cancellationToken
    );
}
