namespace EStudy.Application.Site;

public interface ISiteQueries
{
    Task<string> AnnouncementAsync(CancellationToken ct);
    Task<object> TeacherDirectoryAsync(CancellationToken ct);
}
