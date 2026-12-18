using EStudy.Application.Learning;
using EStudy.Infrastructure;
using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Identity;

if (
    args
    is [
        "--init-platform"
        or "--upgrade-platform"
        or "--bootstrap-platform-admin",
    ]
)
{
    await PlatformCommands.RunAsync(WebApplication.CreateBuilder(), args[0]);
    return;
}

var (hostArgs, runCommand) = LocalCommands.Parse(args);
var builder = OpenApiGeneration.CreateBuilder(hostArgs);
var platformRuntime =
    !OpenApiGeneration.IsActive
    && string.Equals(
        builder.Configuration["Application:Mode"],
        "PlatformV2",
        StringComparison.OrdinalIgnoreCase
    );
var localDemo =
    !platformRuntime
    && (OpenApiGeneration.IsActive || LocalDemoHost.Configure(builder));

if (platformRuntime)
{
    var connection = builder.Configuration.GetConnectionString("PlatformDb")
        ?? throw new InvalidOperationException(
            "Configure ConnectionStrings:PlatformDb for PlatformV2."
        );
    builder.Services.AddPlatform(
        connection,
        builder.Configuration,
        builder.Environment
    );
}
else
    builder.Services.AddInfrastructure(
        builder.Configuration,
        builder.Environment
    );
builder.Services.AddSingleton(new CourseTuitionPolicy(Enabled: !localDemo));
if (!platformRuntime)
    builder.Services.AddScoped<CurrentAccount>();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(OpenApiGeneration.Configure);
if (OpenApiGeneration.IsActive)
    builder.Services.AddOpenApi("standard", OpenApiGeneration.Configure);
builder.Services.AddHealthChecks();
builder.Services.AddApiCookies(builder.Environment, platformRuntime);
if (platformRuntime)
    builder.Services.AddGoogleOidc(builder.Configuration);
builder.Services.AddRateLimiter(ApiRateLimits.Configure);

var app = builder.Build();
if (OpenApiGeneration.IsActive)
{
    app.MapApi(localDemo: true, platformRuntime: false);
    app.Run();
    return;
}
if (runCommand is not null)
{
    await runCommand(app);
    return;
}

if (!app.Environment.IsDevelopment())
    throw new InvalidOperationException(
        "Production deployment is not enabled in this starter."
    );
if (localDemo)
    app.Use(LocalDemoHost.RequireLoopback);

app.Services.ValidateIdentityStartup();
if (
    !platformRuntime
    && app.Configuration.GetValue<bool>("LocalDemo:SeedOnStartup")
)
    await DemoBootstrap.RunAsync(app.Services, reset: false);

app.UseExceptionHandler(errors => errors.Run(ApiErrors.HandleAsync));
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapApi(localDemo, platformRuntime);
if (platformRuntime)
    V2Contract.Verify(app);
app.Run();

public partial class Program { }
