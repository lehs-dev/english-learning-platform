using EStudy.Infrastructure;
using EStudy.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

var connection = Environment.GetEnvironmentVariable("ESTUDY_TEST_DATABASE")
    ?? throw new InvalidOperationException(
        "Use tests/sql/check_schema.py --platform."
    );
var clock = new TestClock();
var services = new ServiceCollection()
    .AddSingleton<TimeProvider>(clock)
    .AddPlatform(connection);
await using var provider = services.BuildServiceProvider(
    new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }
);
await using var scope = provider.CreateAsyncScope();
var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
var ct = CancellationToken.None;
await PlatformSchema.InstallAsync(db, ct);
await SchemaChecks.VerifyAsync(db);

var app = scope.ServiceProvider;
var users = await AccountChecks.RunAsync(app, ct);
var classroom = await ClassroomChecks.RunAsync(app, users, ct);
await PlanningChecks.RunAsync(app, users, clock, ct);
await StudyModeChecks.RunAsync(app, users, ct);
await RetentionChecks.RunAsync(app, users, ct);
await SocialChecks.RunAsync(app, users, ct);
await AccessChecks.RunAsync(app, users, classroom, ct);
await CommandRetryChecks.RunAsync(connection, users.Learner, ct);
Console.WriteLine("PASS platform integration");
