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
                if (
                    http.Request.Path.StartsWithSegments("/api/v2")
                    || http.Request.Path.StartsWithSegments("/api/v3")
                )
                    return V2Call.Problem(
                        http,
                        403,
                        "csrf.invalid",
                        "Invalid CSRF token."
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
