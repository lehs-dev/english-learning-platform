namespace EStudy.Application.Site;

public interface ISiteAnnouncements
{
    Task PublishAnnouncementAsync(
        Guid admin,
        UpdateSiteAnnouncementRequest input,
        CancellationToken ct
    );
}
