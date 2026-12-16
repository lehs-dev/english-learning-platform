namespace EStudy.Application.Media;

public interface IStudyMediaConfiguration
{
    bool Enabled { get; }
    bool AllowsTeacherUploads { get; }
    MediaUsageRights? FindBundledRights(string hash, string mime);
    IReadOnlyList<MediaFixtureApproval> FindConfiguredApprovals(string hash);
}
