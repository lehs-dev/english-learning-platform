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

    public static async Task UpgradeAsync(
        PlatformDbContext db,
        CancellationToken ct
    )
    {
        var assembly = typeof(PlatformSchema).Assembly;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync(
            """
            IF OBJECT_ID('app.CommandReceipts') IS NULL THROW 51002, 'Expected PlatformV2.',1;
            DECLARE @result int;
            EXEC @result=sys.sp_getapplock @Resource='platform:upgrade',@LockMode='Exclusive',@LockOwner='Transaction';
            IF @result<0 THROW 51003, 'Busy',1;
            IF OBJECT_ID('app.SchemaVersions') IS NULL CREATE TABLE app.SchemaVersions(Name nvarchar(200) PRIMARY KEY, Digest varchar(64) NOT NULL, AppliedAt datetime2 DEFAULT SYSUTCDATETIME());
            """,
            ct
        );
        foreach (
            var name in assembly
                .GetManifestResourceNames()
                .Where(x =>
                    x.StartsWith("EStudy.Upgrade.", StringComparison.Ordinal)
                )
                .Order(StringComparer.Ordinal)
        )
        {
            using var reader = new StreamReader(
                assembly.GetManifestResourceStream(name)!
            );
            var sql = (await reader.ReadToEndAsync(ct)).ReplaceLineEndings(
                "\n"
            );
            var digest = Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(
                    System.Text.Encoding.UTF8.GetBytes(sql)
                )
            );
            var old = await db
                .Database.SqlQuery<string>(
                    $"SELECT Digest AS Value FROM app.SchemaVersions WHERE Name={name}"
                )
                .SingleOrDefaultAsync(ct);
            if (old == digest)
                continue;
            if (old != null)
                throw new InvalidOperationException(
                    $"Changed SQL migration: {name}"
                );
            foreach (
                var batch in sql.Split(
                    "\nGO\n",
                    StringSplitOptions.RemoveEmptyEntries
                )
            )
                await db.Database.ExecuteSqlRawAsync(batch, ct);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT app.SchemaVersions(Name,Digest) VALUES({name},{digest})",
                ct
            );
        }
        await tx.CommitAsync(ct);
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
