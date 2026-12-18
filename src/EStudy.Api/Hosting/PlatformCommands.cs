using EStudy.Application.Identity.Profiles;
using EStudy.Infrastructure;
using EStudy.Infrastructure.Persistence;

internal static class PlatformCommands
{
    internal static async Task RunAsync(
        WebApplicationBuilder builder,
        string command
    )
    {
        if (!builder.Environment.IsDevelopment())
            throw new InvalidOperationException(
                "Platform commands require Development."
            );
        var config = builder.Configuration;
        var connection = config.GetConnectionString("PlatformDb")
            ?? throw new InvalidOperationException(
                "Set ConnectionStrings:PlatformDb."
            );
        builder.Services.AddPlatform(connection);
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        if (command == "--init-platform")
        {
            await PlatformSchema.InstallAsync(
                services.GetRequiredService<PlatformDbContext>(),
                CancellationToken.None
            );
            await PlatformSchema.InstallHttpAsync(
                services.GetRequiredService<PlatformDbContext>(),
                CancellationToken.None
            );
        }
        if (command is "--init-platform" or "--upgrade-platform")
            await PlatformSchema.UpgradeAsync(
                services.GetRequiredService<PlatformDbContext>(),
                CancellationToken.None
            );
        else
            await services
                .GetRequiredService<AccountService>()
                .BootstrapAdminAsync(
                    config["PlatformAdmin:Email"]
                        ?? throw new InvalidOperationException(
                            "Set PlatformAdmin:Email."
                        ),
                    config["PlatformAdmin:Password"]
                        ?? throw new InvalidOperationException(
                            "Set PlatformAdmin:Password."
                        ),
                    config["PlatformAdmin:Handle"] ?? "admin",
                    config["PlatformAdmin:Name"] ?? "Admin",
                    CancellationToken.None
                );
    }
}
