using System.Security.Claims;
using EStudy.Application.Identity.V2;
using Microsoft.AspNetCore.Authentication;

internal static class V2GoogleEndpoints
{
    private sealed record Registration(string Handle, string DisplayName);

    private sealed record Empty;

    internal static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
                "/auth/google/start",
                async (
                    HttpContext http,
                    IAuthenticationSchemeProvider schemes
                ) =>
                {
                    http.Response.Cookies.Delete(
                        "EStudy.Google",
                        new CookieOptions { Path = "/api/v2/auth" }
                    );
                    if (
                        await schemes.GetSchemeAsync("EStudy.GoogleOidc")
                        == null
                    )
                        return (IResult)
                            Results.Json(
                                new
                                {
                                    status = 503,
                                    code = "server.unavailable",
                                    title = "Google sign-in is disabled.",
                                    traceId = http.TraceIdentifier,
                                    errors = new { },
                                },
                                contentType: "application/problem+json",
                                statusCode: 503
                            );
                    return Results.Challenge(
                        new AuthenticationProperties
                        {
                            RedirectUri = "/auth/complete",
                        },
                        ["EStudy.GoogleOidc"]
                    );
                }
            )
            .WithName("startGoogleSignIn")
            .RequireRateLimiting("credentials");
        // When configured the OIDC handler consumes this path before routing.
        api.MapGet("/auth/google/callback", () =>
                Results.Redirect("/auth/error")
            )
            .WithName("finishGoogleSignIn");
        api.MapPost(
                "/auth/google/link",
                async (
                    HttpContext http,
                    Empty _,
                    GoogleIdentityService service,
                    CancellationToken ct
                ) =>
                {
                    var session = await service.LinkAsync(
                        Guid.Parse(
                            http.User.FindFirstValue(ClaimTypes.NameIdentifier)!
                        ),
                        http.Request.Cookies["EStudy.Google"] ?? "",
                        http.User.FindFirstValue("estudy.google.proof"),
                        ct
                    );
                    Clear(http);
                    return Results.Ok(V2IdentityEndpoints.Session(session));
                }
            )
            .WithName("linkGoogle")
            .RequireAuthorization();
        api.MapPost(
                "/auth/google/register",
                async (
                    HttpContext http,
                    Registration input,
                    GoogleIdentityService service,
                    CancellationToken ct
                ) =>
                {
                    var registration = await service.RegisterAsync(
                        http.Request.Cookies["EStudy.Google"] ?? "",
                        input.Handle,
                        input.DisplayName,
                        ct
                    );
                    Clear(http);
                    return Results.Json(
                        new { registration.UserId, registration.NextStep },
                        statusCode: 201
                    );
                }
            )
            .WithName("registerGoogle")
            .RequireRateLimiting("registration");
    }

    private static void Clear(HttpContext http) =>
        http.Response.Cookies.Delete(
            "EStudy.Google",
            new CookieOptions { Path = "/api/v2/auth" }
        );
}
