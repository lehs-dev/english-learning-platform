using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Configuration;

public sealed record ApplicationRuntimeOptions(bool LocalDemoEnabled)
{
    public static ApplicationRuntimeOptions Read(
        IConfiguration configuration,
        IHostEnvironment environment
    )
    {
        var mode = configuration["Application:Mode"] ?? "Standard";
        if (mode is not ("Standard" or "LocalDemo"))
            throw new InvalidOperationException(
                "Application:Mode must be Standard or LocalDemo."
            );
        if (mode == "LocalDemo" && !environment.IsDevelopment())
            throw new InvalidOperationException(
                "LocalDemo mode requires the Development environment."
            );
        return new(mode == "LocalDemo");
    }
}
