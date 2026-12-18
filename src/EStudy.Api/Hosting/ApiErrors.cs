using EStudy.Application.Common;
using Microsoft.AspNetCore.Diagnostics;

internal static class ApiErrors
{
    internal static Task HandleAsync(HttpContext context)
    {
        var error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
        if (
            context.Request.Path.StartsWithSegments("/api/v2")
            || context.Request.Path.StartsWithSegments("/api/v3")
        )
        {
            if (error is UseCaseException v2)
                return V2Call
                    .Problem(
                        context,
                        v2.Status,
                        v2.Code,
                        v2.Message,
                        v2.Details
                    )
                    .ExecuteAsync(context);
            if (error is BadHttpRequestException)
                return V2Call
                    .Problem(
                        context,
                        400,
                        "request.invalid",
                        "Invalid request."
                    )
                    .ExecuteAsync(context);
        }
        var result = error switch
        {
            UseCaseException failure => FromUseCase(failure),
            BadHttpRequestException request => Results.Problem(
                statusCode: request.StatusCode
            ),
            _ => Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Unexpected server error."
            ),
        };
        return result.ExecuteAsync(context);
    }

    private static IResult FromUseCase(UseCaseException error)
    {
        var extensions = new Dictionary<string, object?>
        {
            ["code"] = error.Code,
        };
        if (error.Details is not null)
            foreach (var (key, value) in error.Details)
                extensions[key] = value;
        return Results.Problem(
            statusCode: error.Status,
            title: error.Message,
            extensions: extensions
        );
    }
}
