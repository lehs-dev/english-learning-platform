using EStudy.Application.Media;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Media;

internal sealed class LocalMediaConfiguration(
    IConfiguration config,
    IHostEnvironment environment,
    ApplicationRuntimeOptions runtime,
    StudyDbContext db
) : IStudyMediaConfiguration
{
    public bool AllowsTeacherUploads =>
        config.GetValue<bool>("DevelopmentMedia:AllowTeacherUploads");
    public bool Enabled
    {
        get
        {
            if (
                !environment.IsDevelopment()
                || !string.Equals(
                    config["DevelopmentMedia:Enabled"],
                    "true",
                    StringComparison.OrdinalIgnoreCase
                )
            )
                return false;
            var connection = new SqlConnectionStringBuilder(
                db.Database.GetConnectionString()
            );
            var host = connection.DataSource.Split(',')[0];
            if (host.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
                host = host[4..];
            return host is ("localhost" or "127.0.0.1")
                && connection.InitialCatalog.StartsWith(
                    "EStudy",
                    StringComparison.Ordinal
                );
        }
    }

    public MediaUsageRights? FindBundledRights(string hash, string mime) =>
        runtime.LocalDemoEnabled
            ? BundledMediaCatalog.FindRights(hash, mime)
            : null;

    public IReadOnlyList<MediaFixtureApproval> FindConfiguredApprovals(
        string hash
    ) =>
        config
            .GetSection("DevelopmentMedia:Approved")
            .GetChildren()
            .Where(row =>
                string.Equals(
                    row["Sha256"],
                    hash,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .Select(row => new MediaFixtureApproval(
                row["RightsKind"],
                row["MimeType"],
                row["LanguageCode"],
                row["Evidence"],
                row["Attribution"]
            ))
            .ToArray();
}
