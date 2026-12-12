using EStudy.Application.Learning;
using EStudy.Infrastructure;
using EStudy.Infrastructure.AcademicDemo;
using EStudy.Infrastructure.Identity;

var (hostArgs, runCommand) = LocalCommands.Parse(args);
var builder = WebApplication.CreateBuilder(hostArgs);
var academicDemo = AcademicDemoHost.Configure(builder);

builder.Services.AddInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(new CourseTuitionPolicy(Enabled: !academicDemo));
builder.Services.AddScoped<CurrentAccount>();
builder.Services.AddAuthorization();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddApiCookies(builder.Environment);
builder.Services.AddRateLimiter(ApiRateLimits.Configure);

var app = builder.Build();
if (runCommand is not null)
{
    await runCommand(app);
    return;
}

if (!app.Environment.IsDevelopment())
    throw new InvalidOperationException(
        "Production deployment is not enabled in this starter."
    );
if (academicDemo)
    app.Use(AcademicDemoHost.RequireLoopback);

app.Services.ValidateIdentityStartup();
if (app.Configuration.GetValue<bool>("AcademicDemo:SeedOnStartup"))
    await AcademicBootstrap.RunAsync(app.Services, reset: false);

app.UseExceptionHandler(errors => errors.Run(ApiErrors.HandleAsync));
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapApi(academicDemo);
app.Run();

public partial class Program { }
