using System.Security.Claims;
using EStudy.Application.Identity.V2;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;

internal static class PlatformGoogle
{
    internal static void AddGoogleOidc(
        this IServiceCollection services,
        IConfiguration config
    )
    {
        if (
            config["Google:ClientId"] is not { Length: > 0 } id
            || config["Google:ClientSecret"] is not { Length: > 0 } secret
        )
            return;
        var origin = new Uri(config["Email:PublicOrigin"]!);
        if (origin.Scheme != "https")
            throw new InvalidOperationException(
                "Google sign-in requires a trusted HTTPS origin."
            );
        services
            .AddAuthentication()
            .AddOpenIdConnect("EStudy.GoogleOidc", options =>
            {
                options.Authority = "https://accounts.google.com";
                options.ClientId = id;
                options.ClientSecret = secret;
                options.CallbackPath = "/api/v2/auth/google/callback";
                options.SignInScheme = V2AuthenticationSchemes.Platform;
                options.ResponseType = "code";
                options.ResponseMode = "query";
                options.UsePkce = true;
                options.MapInboundClaims = false;
                options.Scope.Clear();
                options.Scope.Add("openid");
                options.Scope.Add("email");
                options.SaveTokens = false;
                options.Events = new OpenIdConnectEvents
                {
                    OnRedirectToIdentityProvider = ctx =>
                    {
                        ctx.ProtocolMessage.RedirectUri = new Uri(
                            origin,
                            options.CallbackPath.Value!
                        ).AbsoluteUri;
                        return Task.CompletedTask;
                    },
                    OnRemoteFailure = ctx =>
                    {
                        ctx.HandleResponse();
                        ctx.Response.Redirect("/auth/error");
                        return Task.CompletedTask;
                    },
                    OnTicketReceived = async ctx =>
                    {
                        ctx.HandleResponse();
                        var principal = ctx.Principal!;
                        var service =
                            ctx.HttpContext.RequestServices.GetRequiredService<GoogleIdentityService>();
                        var (location, token) = await service.FinishAsync(
                            principal.FindFirstValue("sub") ?? "",
                            principal.FindFirstValue("email") ?? "",
                            bool.TryParse(
                                principal.FindFirstValue("email_verified"),
                                out var ok
                            ) && ok,
                            ctx.HttpContext.RequestAborted
                        );
                        if (token != null)
                            ctx.Response.Cookies.Append(
                                "EStudy.Google",
                                token,
                                new CookieOptions
                                {
                                    Secure = true,
                                    HttpOnly = true,
                                    SameSite = SameSiteMode.Lax,
                                    Path = "/api/v2/auth",
                                    MaxAge = TimeSpan.FromMinutes(10),
                                }
                            );
                        ctx.Response.Redirect(location);
                    },
                };
            });
    }
}
