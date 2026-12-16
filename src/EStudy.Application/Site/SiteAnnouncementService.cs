using EStudy.Application.SelfStudy;

namespace EStudy.Application.Site;

public sealed class SiteAnnouncementService(
    ISiteAnnouncementStore announcements,
    TimeProvider clock
) : ISiteAnnouncements
{
    public async Task PublishAnnouncementAsync(
        Guid administratorId,
        UpdateSiteAnnouncementRequest request,
        CancellationToken cancellationToken
    )
    {
        var announcement = request.Announcement?.Trim();
        if (announcement is null || announcement.Length > 400)
            throw SelfStudyErrors.Invalid("Thông báo tối đa 400 ký tự.");
        await using var transaction = await announcements.BeginAsync(
            cancellationToken
        );
        var previous = await announcements.ReadAsync(cancellationToken);
        if (previous == announcement)
            return;
        await announcements.WriteAsync(
            administratorId,
            announcement,
            previous,
            clock.GetUtcNow(),
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
    }
}
