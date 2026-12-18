using EStudy.Application.Learning;
using EStudy.Infrastructure;
using EStudy.Infrastructure.Development;
using EStudy.Infrastructure.Identity;

if (args is ["--init-platform" or "--bootstrap-platform-admin"])
{
    await PlatformCommands.RunAsync(WebApplication.CreateBuilder(), args[0]);
    return;
}

var (hostArgs, runCommand) = LocalCommands.Parse(args);
var builder = OpenApiGeneration.CreateBuilder(hostArgs);
var localDemo = OpenApiGeneration.IsActive || LocalDemoHost.Configure(builder);

builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(new CourseTuitionPolicy(Enabled: !localDemo));
builder.Services.AddScoped<CurrentAccount>();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(OpenApiGeneration.Configure);
if (OpenApiGeneration.IsActive)
    builder.Services.AddOpenApi("standard", OpenApiGeneration.Configure);
builder.Services.AddHealthChecks();
builder.Services.AddApiCookies(builder.Environment);
builder.Services.AddRateLimiter(ApiRateLimits.Configure);

var app = builder.Build();
if (OpenApiGeneration.IsActive)
{
    app.MapApi(localDemo: true);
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
if (app.Configuration.GetValue<bool>("LocalDemo:SeedOnStartup"))
    await DemoBootstrap.RunAsync(app.Services, reset: false);

app.UseExceptionHandler(errors => errors.Run(ApiErrors.HandleAsync));
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapApi(localDemo);
app.Run();

public partial class Program { }
