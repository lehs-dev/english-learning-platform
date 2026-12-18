using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

public static class PlatformSchema
{
    // SQL owns the baseline, starts its own transaction and refuses a nonempty database.
    public static async Task InstallHttpAsync(
        PlatformDbContext db,
        CancellationToken ct
    )
    {
        await using var stream =
            typeof(PlatformSchema).Assembly.GetManifestResourceStream(
                "EStudy.Http.sql"
            )!;
        using var reader = new StreamReader(stream);
        await db.Database.ExecuteSqlRawAsync(
            await reader.ReadToEndAsync(ct),
            ct
        );
    }

    public static async Task InstallAsync(
        PlatformDbContext db,
        CancellationToken ct
    )
    {
        await using var stream =
            typeof(PlatformSchema).Assembly.GetManifestResourceStream(
                "EStudy.Platform.sql"
            )
            ?? throw new InvalidOperationException("Missing platform schema.");
        using var reader = new StreamReader(stream);
        var script = await reader.ReadToEndAsync(ct);
        await db.Database.ExecuteSqlRawAsync(script, ct);
    }
}
