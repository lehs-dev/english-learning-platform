using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Development.Seeding;

internal static class LocalDemoDatabase
{
    public static void Require(StudyDbContext db)
    {
        var connection = db.Database.GetDbConnection();
        var host = connection
            .DataSource.ToLowerInvariant()
            .Split(',', 2)[0]
            .Trim();
        if (host.StartsWith("tcp:", StringComparison.Ordinal))
            host = host[4..].Trim();
        if (
            host
                is not (
                    "localhost"
                    or "127.0.0.1"
                    or "[::1]"
                    or "::1"
                    or "(local)"
                    or "."
                )
            || !connection.Database.Equals(
                DemoBootstrap.DatabaseName,
                StringComparison.Ordinal
            )
        )
            throw new InvalidOperationException(
                "Use the dedicated EStudyDemo database on local SQL Server."
            );
    }
}
