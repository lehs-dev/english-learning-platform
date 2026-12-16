using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Development.Seeding;
using EStudy.Infrastructure.Development.Upgrades;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;

internal static class LocalCommands
{
    private static readonly Dictionary<
        string,
        Func<WebApplication, Task>
    > Commands = new(StringComparer.Ordinal)
    {
        ["--seed-demo"] = app =>
            DemoBootstrap.RunAsync(app.Services, reset: false),
        ["--reset-demo"] = app =>
            DemoBootstrap.RunAsync(app.Services, reset: true),
        ["--seed-demo-vocabulary"] = app =>
            LocalDemoVocabulary.SeedAsync(app.Services),
        ["--seed-demo-curriculum"] = app =>
            LocalDemoCurriculum.SeedAsync(app.Services, app.Configuration),
        ["--seed-local"] = SeedLocalAsync,
        ["--bootstrap-governance"] = BootstrapGovernanceAsync,
        ["--upgrade-governance"] = UpgradeGovernanceAsync,
    };

    internal static (string[] HostArgs, Func<WebApplication, Task>? Run) Parse(
        string[] args
    )
    {
        var commands = args.Where(Commands.ContainsKey).Distinct().ToArray();
        if (commands.Length > 1)
            throw new InvalidOperationException(
                "Run one local seed command at a time."
            );

        return (
            args.Where(arg => !Commands.ContainsKey(arg)).ToArray(),
            commands.Length == 0
                ? null
                : app => RunDevelopmentCommandAsync(app, Commands[commands[0]])
        );
    }

    private static Task RunDevelopmentCommandAsync(
        WebApplication app,
        Func<WebApplication, Task> command
    )
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException(
                "Local commands require the Development environment."
            );
        return command(app);
    }

    private static Task SeedLocalAsync(WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
            throw new InvalidOperationException(
                "Local bootstrap requires Development."
            );

        var config = app.Configuration.GetSection("LocalSeed");
        return LocalBootstrap.RunAsync(
            app.Services,
            config["CreatorEmail"]
                ?? throw new InvalidOperationException(
                    "Set LocalSeed:CreatorEmail."
                ),
            config["AdminEmail"]
                ?? throw new InvalidOperationException(
                    "Set LocalSeed:AdminEmail."
                ),
            config["EmergencyAdminEmail"],
            config["TeacherReviewAdminEmail"]
        );
    }

    private static Task BootstrapGovernanceAsync(WebApplication app)
    {
        var config = app.Configuration.GetSection("GovernanceBootstrap");
        if (!Guid.TryParse(config["TargetId"], out var target))
            throw new InvalidOperationException(
                "Set GovernanceBootstrap:TargetId."
            );
        return ControlledGovernanceBootstrap.RunAsync(
            app.Services,
            target,
            config["Reason"] ?? ""
        );
    }

    private static Task UpgradeGovernanceAsync(WebApplication app)
    {
        var config = app.Configuration.GetSection("GovernanceUpgrade");
        return ControlledGovernanceUpgrade.RunAsync(
            app.Services,
            config["Database"] ?? "",
            config["Version"] ?? "",
            config["Reason"] ?? ""
        );
    }
}
