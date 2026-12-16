using System.ComponentModel.DataAnnotations;
using EStudy.Application.Identity;
using Microsoft.AspNetCore.Antiforgery;

internal static class AuthenticationEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        api.MapGet("/auth/csrf", (HttpContext ctx, IAntiforgery antiforgery) =>
        {
            ctx.Response.Headers.CacheControl = "no-store";
            return TypedResults.Ok(
                new CsrfTokenResponse(
                    antiforgery.GetAndStoreTokens(ctx).RequestToken
                )
            );
        });

        api.MapPost(
                "/auth/register",
                async (
                    RegistrationInput input,
                    RegistrationService registration,
                    CancellationToken ct
                ) =>
                {
                    await registration.RegisterAsync(input, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("registration");

        api.MapPost(
                "/auth/confirm-email",
                async (
                    ConfirmEmailRequest input,
                    RegistrationService registration,
                    CancellationToken ct
                ) =>
                {
                    await registration.ConfirmAsync(
                        input.UserId,
                        input.Token,
                        ct
                    );
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("confirmation");

        api.MapPost(
                "/auth/resend-confirmation",
                async (
                    ResendConfirmationRequest input,
                    RegistrationService registration,
                    CancellationToken ct
                ) =>
                {
                    await registration.ResendAsync(input.Email, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("confirmation-resend");

        api.MapPost(
                "/auth/login",
                async (
                    SignInRequest input,
                    IIdentityAccess identity,
                    CancellationToken ct
                ) =>
                {
                    if (!ValidCredentials(input))
                        return Results.Unauthorized();
                    return await identity.LoginAsync(
                        input.Email.Trim(),
                        input.Password,
                        input.RememberMe,
                        ct
                    )
                        ? Results.NoContent()
                        : Results.Unauthorized();
                }
            )
            .RequireRateLimiting("credentials");

        api.MapPost(
                "/auth/teacher-login",
                async (
                    TeacherSignInRequest input,
                    TeacherPartnershipService partnership,
                    CancellationToken ct
                ) =>
                    await partnership.LoginAsync(
                        input.Username,
                        input.Password,
                        ct
                    )
                        ? Results.NoContent()
                        : Results.Unauthorized()
            )
            .RequireRateLimiting("credentials");

        api.MapPost(
                "/auth/forgot-password",
                async (
                    ForgotPasswordRequest input,
                    PasswordRecoveryService recovery,
                    CancellationToken ct
                ) =>
                {
                    await recovery.RequestAsync(input.Email, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("forgot-password");

        api.MapPost(
                "/auth/reset-password",
                async (
                    PasswordResetInput input,
                    PasswordRecoveryService recovery,
                    CancellationToken ct
                ) =>
                {
                    await recovery.ResetAsync(input, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("reset-password");

        api.MapPost(
                "/auth/logout",
                async (
                    IIdentityAccess identity,
                    IAdminMfa mfa,
                    CancellationToken ct
                ) =>
                {
                    await mfa.RevokeCurrentAsync(ct);
                    await identity.LogoutAsync(ct);
                    return Results.NoContent();
                }
            )
            .RequireAuthorization();

        api.MapGet(
                "/auth/me",
                async (CurrentAccount account, CancellationToken ct) =>
                {
                    var actor = await account.RequireAsync(ct);
                    return TypedResults.Ok(
                        new AccountSessionResponse(
                            actor.Id,
                            actor.Permissions,
                            actor.AccountKind
                        )
                    );
                }
            )
            .RequireAuthorization();

        var mfa = api.MapGroup("/admin/mfa").RequireAuthorization().NoStore();

        mfa.MapGet("", (IAdminMfa service, CancellationToken ct) =>
            service.StatusAsync(ct)
        );

        mfa.MapPost(
            "/challenge",
            (
                AdminMfaStartInput input,
                IAdminMfa service,
                CancellationToken ct
            ) => service.StartAsync(input, ct)
        );

        mfa.MapPost(
            "/verify",
            (
                AdminMfaVerifyInput input,
                IAdminMfa service,
                CancellationToken ct
            ) => service.VerifyAsync(input, ct)
        );

        mfa.MapGet("/workspace", (IAdminMfa service, CancellationToken ct) =>
            service.RequireWorkspaceAsync(false, ct)
        );

        mfa.MapGet(
            "/sensitive-check",
            (IAdminMfa service, CancellationToken ct) =>
                service.RequireWorkspaceAsync(true, ct)
        );
    }

    private static bool ValidCredentials(SignInRequest input) =>
        input.Email is { Length: > 0 and <= 254 }
        && new EmailAddressAttribute().IsValid(input.Email.Trim())
        && input.Password is { Length: >= 8 and <= 128 };
}
