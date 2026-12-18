using EStudy.Application.Common;
using EStudy.Infrastructure;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using static PlatformAssert;

internal static class CommandRetryChecks
{
    public static async Task RunAsync(
        string connection,
        Guid learner,
        CancellationToken ct
    )
    {
        // Install only after the baseline checks, on the disposable test database.
        var builder = Host.CreateEmptyApplicationBuilder(
            new HostApplicationBuilderSettings()
        );
        builder.Configuration["Email:PublicOrigin"] = "https://localhost";
        builder.Configuration["Email:Host"] = "localhost";
        builder.Configuration["Email:From"] = "qa@example.test";
        builder.Services.AddPlatform(
            connection,
            builder.Configuration,
            builder.Environment
        );
        using var host = builder.Build();
        await using var scope = host.Services.CreateAsyncScope();
        var app = scope.ServiceProvider;
        var db = app.GetRequiredService<PlatformDbContext>();
        await PlatformSchema.InstallHttpAsync(db, ct);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE dbo.AspNetUsers SET EmailConfirmed=1 WHERE Id={learner}",
            ct
        );
        await db.Database.ExecuteSqlRawAsync(
            "CREATE SEQUENCE app.ReceiptTry AS int START WITH 1 INCREMENT BY 1"
        );
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER app.FailFirstReceipt ON app.CommandReceipts AFTER INSERT AS
            BEGIN
                DECLARE @step int = NEXT VALUE FOR app.ReceiptTry;
                IF @step=1 THROW 51101, 'Injected retry signal', 1;
            END
            """
        );
        var command = app.GetRequiredService<PlatformCommand>();
        var key = Guid.NewGuid();
        var browser = Guid.NewGuid();
        byte[] hash = new byte[32];
        var calls = 0;
        Task<CommandReceipt> CompleteAsync() =>
            command.ExecuteAsync(
                learner,
                browser,
                "attempt",
                false,
                key,
                hash,
                async () =>
                {
                    calls++;
                    await db.Database.ExecuteSqlInterpolatedAsync(
                        $"INSERT study.DeviceLeases VALUES ({learner},{browser},{key},{command.Utc})",
                        ct
                    );
                    return new CommandReceipt(hash, 200, "done");
                },
                null,
                ct
            );
        var result = await CompleteAsync();
        Check(
            result.Body == "done" && calls == 2,
            "receipt failure rolls back writes and retries the whole platform command"
        );
        Check(
            (await CompleteAsync()).Body == "done" && calls == 2,
            "replay skips execution after retry"
        );
    }
}
