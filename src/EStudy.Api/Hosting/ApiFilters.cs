using Microsoft.AspNetCore.Antiforgery;

internal static class ApiFilters
{
    internal static RouteGroupBuilder NoStore(this RouteGroupBuilder group) =>
        group.AddEndpointFilter(
            (context, next) =>
            {
                context.HttpContext.Response.Headers.CacheControl = "no-store";
                return next(context);
            }
        );

    internal static async ValueTask<object?> ValidateCsrf(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var http = context.HttpContext;
        var method = http.Request.Method;
        if (
            !HttpMethods.IsGet(method)
            && !HttpMethods.IsHead(method)
            && !HttpMethods.IsOptions(method)
        )
        {
            try
            {
                await http
                    .RequestServices.GetRequiredService<IAntiforgery>()
                    .ValidateRequestAsync(http);
            }
            catch (AntiforgeryValidationException)
            {
                if (http.Request.Path.StartsWithSegments("/api/v2"))
                    return Results.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        title: "Invalid CSRF token.",
                        extensions: new Dictionary<string, object?>
                        {
                            ["code"] = "csrf.invalid",
                        }
                    );
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid CSRF token."
                );
            }
        }
        return await next(context);
    }
}
