using EStudy.Application.Identity.Accounts;
using EStudy.Infrastructure.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Development;

internal sealed class DevelopmentTrialAccountProvider(
    IConfiguration configuration,
    IHostEnvironment environment,
    ApplicationRuntimeOptions runtime
) : ITrialAccountProvider
{
    public TrialAccountCredentials? Find() =>
        environment.IsDevelopment()
        && runtime.LocalDemoEnabled
        && configuration["LocalDemo:LearnerPassword"]
            is { Length: > 0 } password
            ? new(DemoBootstrap.Demo, password)
            : null;
}
