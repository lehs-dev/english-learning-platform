using System.Security.Claims;
using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;

internal static class ApiCookies
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);

    internal static void AddApiCookies(
        this IServiceCollection services,
        IHostEnvironment environment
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
