using System.Security.Claims;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Identity.V2;
using EStudy.Domain.Identity.Profiles;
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

        api.MapPost(
                "/auth/forgot-password",
                async (
                    V2EmailInput input,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    await identity.ForgotAsync(input.Email, ct);
                    return Results.StatusCode(202);
                }
            )
            .WithName("forgotPassword")
            .RequireRateLimiting("credentials");
        api.MapPost(
                "/auth/reset-password",
                async (
                    ResetInput input,
                    V2IdentityService identity,
                    CancellationToken ct
                ) =>
                {
                    await identity.ResetAsync(input.Token, input.Password, ct);
                    return Results.NoContent();
                }
            )
            .WithName("resetPassword")
            .RequireRateLimiting("credentials");
        V2Call.Map(api, "patchProfile", async c =>
        {
            var old = c.Command.User;
            await c.Get<AccountService>()
                .EditAsync(
                    c.Actor,
                    c.Optional("displayName") ?? old.DisplayName,
                    c.Body.TryGetProperty("avatarUrl", out var v)
                        ? v.GetString()
                        : old.AvatarUrl,
                    c.Stamp,
                    c.Ct
                );
            return Session(
                await c.Get<V2IdentityService>().RequireAsync(c.Actor, c.Ct)
            );
        });
        V2Call.Map(api, "getPreferences", async c => new
        {
            preferences = Preferences(
                await c.Get<AccountService>().PreferencesAsync(c.Actor, c.Ct)
            ),
        });
        V2Call.Map(api, "patchPreferences", async c =>
        {
            var service = c.Get<AccountService>();
            var p = await service.PreferencesAsync(c.Actor, c.Ct)
                ?? throw V2Call.Missing();
            if (p.CurrentLevel == null || p.TargetLevel == null)
                throw new EStudy.Application.Common.UseCaseException(
                    409,
                    "resource.invalid_state",
                    "Update this profile with study settings."
                );
            return Preferences(
                await service.SetPreferencesAsync(
                    c.Actor,
                    new(
                        p.CurrentLevel,
                        p.TargetLevel,
                        p.MinutesPerDay,
                        "Asia/Ho_Chi_Minh",
                        c.Optional("accent") ?? p.Accent,
                        p.Goal,
                        c.Flag("inRanking") ?? p.InRanking,
                        c.Flag("allowFriendRequests") ?? p.AllowFriendRequests
                    ),
                    c.Stamp,
                    c.Ct
                )
            );
        });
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

    internal static V2SessionResponse Session(V2IdentitySnapshot snapshot) =>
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

    private sealed record ResetInput(string Token, string Password);

    private static object? Preferences(LearnerProfile? p) =>
        p?.CurrentLevel == null || p.TargetLevel == null
            ? null
            : new
            {
                currentLevel = V2Call.Level(p.CurrentLevel.Value),
                targetLevel = V2Call.Level(p.TargetLevel.Value),
                p.MinutesPerDay,
                p.Accent,
                utcOffset = "+07:00",
                p.InRanking,
                p.AllowFriendRequests,
                p.Stamp,
                onboardedAt = V2Call.Utc(p.OnboardedAt),
            };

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

    internal sealed record V2SessionResponse(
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
