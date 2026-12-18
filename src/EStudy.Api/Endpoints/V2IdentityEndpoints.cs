using System.Security.Claims;
using EStudy.Application.Identity.V2;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;

internal static class V2IdentityEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
                "/auth/csrf",
                (HttpContext context, IAntiforgery antiforgery) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return Results.Ok(
                        new V2TokenResponse(
                            antiforgery.GetAndStoreTokens(context).RequestToken
                                ?? ""
                        )
                    );
                }
            )
            .WithName("getCsrfToken");

        api.MapPost(
                "/auth/register",
                async (
                    V2RegisterInput input,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    var result = await identity.RegisterAsync(
                        input.Email,
                        input.Password,
                        input.DisplayName,
                        input.Handle,
                        ct
                    );
                    return Results.Json(
                        new V2RegistrationResponse(
                            result.UserId,
                            "VerifyEmail"
                        ),
                        statusCode: StatusCodes.Status201Created
                    );
                }
            )
            .WithName("register")
            .RequireRateLimiting("registration");

        api.MapPost(
                "/auth/confirm-email",
                async (
                    V2TokenInput input,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    await identity.ConfirmEmailAsync(input.Token, ct);
                    return Results.NoContent();
                }
            )
            .WithName("confirmEmail")
            .RequireRateLimiting("confirmation");

        api.MapPost(
                "/auth/resend-confirmation",
                async (
                    V2EmailInput input,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    await identity.ResendAsync(input.Email, ct);
                    return Results.Accepted();
                }
            )
            .WithName("resendConfirmation")
            .RequireRateLimiting("confirmation-resend");

        api.MapPost(
                "/auth/login",
                async (
                    V2LoginInput input,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    var snapshot = await identity.LoginAsync(
                        input.Email,
                        input.Password,
                        input.RememberMe,
                        ct
                    );
                    return Results.Ok(Session(snapshot));
                }
            )
            .WithName("login")
            .RequireRateLimiting("credentials");

        api.MapPost(
                "/auth/logout",
                async (
                    V2EmptyInput _,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    await identity.LogoutAsync(ct);
                    return Results.NoContent();
                }
            )
            .WithName("logout")
            .RequireAuthorization();

        api.MapGet(
                "/me",
                async (
                    HttpContext context,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    var userId = RequireUserId(context);
                    return Results.Ok(
                        Session(await identity.RequireAsync(userId, ct))
                    );
                }
            )
            .WithName("getSession")
            .RequireAuthorization();
    }

    private static Guid RequireUserId(HttpContext context) =>
        Guid.TryParse(
            context.User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId
        )
            ? userId
            : throw new EStudy.Application.Common.UseCaseException(
                401,
                "session.expired",
                "Sign in again."
            );

    private static V2SessionResponse Session(V2IdentitySnapshot snapshot) =>
        new(
            snapshot.UserId,
            snapshot.Handle,
            snapshot.PublicCode,
            snapshot.DisplayName,
            snapshot.AvatarUrl,
            snapshot.AccountKind,
            snapshot.Permissions.Order(StringComparer.Ordinal).ToArray(),
            snapshot.EmailVerified,
            snapshot.AccountKind == "Learner" && !snapshot.Onboarded,
            snapshot.EmailVerified
                ? snapshot.Onboarded || snapshot.AccountKind != "Learner"
                    ? snapshot.AccountKind switch
                    {
                        "Teacher" => "Teach",
                        "Admin" => "Admin",
                        _ => "Learn",
                    }
                    : "Onboarding"
                : "VerifyEmail",
            snapshot.Stamp
        );

    private sealed record V2TokenResponse(string Token);

    private sealed record V2TokenInput(string Token);

    private sealed record V2EmailInput(string Email);

    private sealed record V2RegisterInput(
        string Email,
        string Password,
        string DisplayName,
        string Handle
    );

    private sealed record V2LoginInput(
        string Email,
        string Password,
        bool RememberMe = false
    );

    private sealed record V2EmptyInput;

    private sealed record V2RegistrationResponse(Guid UserId, string NextStep);

    private sealed record V2SessionResponse(
        Guid UserId,
        string Handle,
        string PublicCode,
        string DisplayName,
        string? AvatarUrl,
        string AccountKind,
        IReadOnlyList<string> Permissions,
        bool EmailVerified,
        bool OnboardingRequired,
        string NextStep,
        byte[] Stamp
    );
}
