using System.Net;
using EStudy.Infrastructure.Configuration;
using EStudy.Infrastructure.Development;
using Microsoft.Data.SqlClient;

internal static class LocalDemoHost
{
    internal static bool Configure(WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        var enabled = ApplicationRuntimeOptions
            .Read(config, builder.Environment)
            .LocalDemoEnabled;
        if (config["LocalDemo:SqlPassword"] is not { Length: > 0 } password)
            return enabled;
        if (!enabled || !DemoBootstrap.IsTarget(config))
            throw new InvalidOperationException(
                "LocalDemo:SqlPassword requires the local Development demo database."
            );

        var connection = new SqlConnectionStringBuilder(
            config.GetConnectionString("StudyDb")
        )
        {
            Password = password,
        };
        config["ConnectionStrings:StudyDb"] = connection.ConnectionString;
        return enabled;
    }

    internal static Task RequireLoopback(
        HttpContext context,
        RequestDelegate next
    )
    {
        var address = context.Connection.RemoteIpAddress;
        if (address?.IsIPv4MappedToIPv6 == true)
            address = address.MapToIPv4();
        if (address is not null && IPAddress.IsLoopback(address))
            return next(context);

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
