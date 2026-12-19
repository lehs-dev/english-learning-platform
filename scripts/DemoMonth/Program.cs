using EStudy.Infrastructure;
using EStudy.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

if (
    args.Length is < 1 or > 2
    || args[0] is not ("seed" or "verify" or "extend")
    || !File.Exists("contracts/EStudy.Api.v3.json")
)
    throw new ArgumentException(
        "Run seed [xlsx], extend or verify from the repository root."
    );
var connection = new SqlConnectionStringBuilder(
    Environment.GetEnvironmentVariable("ConnectionStrings__PlatformDb")
);
if (
    !System.Text.RegularExpressions.Regex.IsMatch(
        connection.DataSource,
        @"^127\.0\.0\.1,\d+$"
    )
    || !System.Text.RegularExpressions.Regex.IsMatch(
        connection.InitialCatalog,
        @"^EStudyMonth[0-9]{0,8}$"
    )
)
    throw new ArgumentException(
        "Only a local EStudyMonth database is allowed."
    );

var clock = new DemoClock();
var builder = Host.CreateEmptyApplicationBuilder(
    new HostApplicationBuilderSettings()
);
builder.Configuration["Email:PublicOrigin"] = "https://localhost";
builder.Configuration["Email:Host"] = "localhost";
builder.Configuration["Email:From"] = "demo@example.test";
builder.Services.AddSingleton<TimeProvider>(clock);
builder.Services.AddPlatform(
    connection.ConnectionString,
    builder.Configuration,
    builder.Environment
);
using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
db.Database.SetCommandTimeout(180);
db.Database.AutoSavepointsEnabled = false;
var ct = CancellationToken.None;
var seed = new Month(scope.ServiceProvider, db, clock);
if (args[0] == "verify")
{
    await new DemoChecks(db).Check();
    return;
}
if (args[0] == "extend")
{
    await using var update = await db.Database.BeginTransactionAsync();
    await scope
        .ServiceProvider.GetRequiredService<EStudy.Application.Common.IPlatformSession>()
        .LockAsync("demo:month:extend", ct);
    await new DemoChecks(db).Check();
    await seed.Extend();
    await update.CommitAsync();
    Console.WriteLine("Updated level paths through C2.");
    return;
}
var reference = await Console.In.ReadToEndAsync();
if (!reference.Contains("INSERT lex.Sounds"))
    throw new ArgumentException("Missing demo-reference input");
var master = new SqlConnectionStringBuilder(connection.ConnectionString)
{
    InitialCatalog = "master",
};
await using (var sql = new SqlConnection(master.ConnectionString))
{
    await sql.OpenAsync();
    await using var create = sql.CreateCommand();
    create.CommandText =
        $"IF DB_ID(N'{connection.InitialCatalog}') IS NULL CREATE DATABASE [{connection.InitialCatalog}]";
    await create.ExecuteNonQueryAsync();
}
if (
    await db
        .Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables")
        .SingleAsync() == 0
)
{
    await PlatformSchema.InstallAsync(db, ct);
    await PlatformSchema.InstallHttpAsync(db, ct);
    await PlatformSchema.UpgradeAsync(db, ct);
}

// SQL schema installation has its own transactions. All demo data commits together.
await using var tx = await db.Database.BeginTransactionAsync();
var occupied = await db
    .Database.SqlQueryRaw<int>(
        """
        SELECT CASE WHEN OBJECT_ID('app.CommandReceipts') IS NULL
            OR EXISTS(SELECT 1 FROM app.Profiles WITH(TABLOCKX,HOLDLOCK))
            OR EXISTS(SELECT 1 FROM dbo.AspNetUsers)
            OR EXISTS(SELECT 1 FROM catalog.Topics)
            THEN 1 ELSE 0 END AS [Value]
        """
    )
    .SingleAsync();
if (occupied != 0)
{
    Console.Error.WriteLine(
        "Database đã có dữ liệu hoặc chưa đúng schema. Dùng verify để kiểm tra hoặc chọn ESTUDY_MONTH_DB mới."
    );
    Environment.ExitCode = 1;
    return;
}
await seed.Run(reference, args.ElementAtOrDefault(1));
await new DemoChecks(db).Check();
await tx.CommitAsync();
Console.WriteLine("Committed " + connection.InitialCatalog);
