namespace EStudy.Application.Site;

public interface ISiteQueries
{
    Task<string> AnnouncementAsync(CancellationToken ct);
    Task<IEnumerable<TeacherDirectoryEntry>> TeacherDirectoryAsync(
        CancellationToken ct
    );
}
