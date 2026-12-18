using System.Security.Claims;
using EStudy.Application.Identity.V2;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Identity.V2;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

internal static class ApiCookies
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);

    internal static void AddApiCookies(
        this IServiceCollection services,
        IHostEnvironment environment,
        bool platformRuntime = false
    )
    {
        var policy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SecurePolicy = policy;
        });
        if (platformRuntime)
        {
            services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme =
                        V2AuthenticationSchemes.Platform;
                    options.DefaultChallengeScheme =
                        V2AuthenticationSchemes.Platform;
                    options.DefaultSignInScheme =
                        V2AuthenticationSchemes.Platform;
                })
                .AddCookie(V2AuthenticationSchemes.Platform, options =>
                {
                    options.Cookie.Name = "EStudy.Session";
                    options.Cookie.HttpOnly = true;
                    options.Cookie.SameSite = SameSiteMode.Lax;
                    options.Cookie.SecurePolicy = policy;
                    options.ExpireTimeSpan = SessionLifetime;
                    options.SlidingExpiration = false;
                    options.Events.OnValidatePrincipal =
                        PlatformSessionValidation.ValidateAsync;
                    options.Events.OnRedirectToLogin = context =>
                        V2Call
                            .Problem(
                                context.HttpContext,
                                401,
                                "session.expired",
                                "Sign in again."
                            )
                            .ExecuteAsync(context.HttpContext);
                    options.Events.OnRedirectToAccessDenied = context =>
                        V2Call
                            .Problem(
                                context.HttpContext,
                                403,
                                "platform.forbidden",
                                "Access denied."
                            )
                            .ExecuteAsync(context.HttpContext);
                });
            return;
        }

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = policy;
            options.ExpireTimeSpan = SessionLifetime;
            options.SlidingExpiration = false;
            options.Events.OnSigningIn = IssueSessionAsync;
            options.Events.OnValidatePrincipal =
                IdentitySessionValidation.ValidateAsync;
            options.Events.OnRedirectToLogin = context =>
                SetStatus(context.Response, StatusCodes.Status401Unauthorized);
            options.Events.OnRedirectToAccessDenied = context =>
                SetStatus(context.Response, StatusCodes.Status403Forbidden);
        });
    }

    private static Task IssueSessionAsync(CookieSigningInContext context)
    {
        if (context.Principal?.Identity is not ClaimsIdentity identity)
            throw new InvalidOperationException(
                "Authenticated Identity ticket required."
            );
        foreach (var claim in identity.FindAll(MfaSessionClaim.Type).ToArray())
            identity.RemoveClaim(claim);
        identity.AddClaim(
            new Claim(MfaSessionClaim.Type, Guid.NewGuid().ToString("D"))
        );

        var properties = context.Properties;
        var issued = properties.IssuedUtc ?? TimeProvider.System.GetUtcNow();
        properties.ExpiresUtc =
            issued
            + (
                properties.IsPersistent
                    ? TimeSpan.FromDays(30)
                    : SessionLifetime
            );
        properties.AllowRefresh = false;
        return Task.CompletedTask;
    }

    private static Task SetStatus(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
