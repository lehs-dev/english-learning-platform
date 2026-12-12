using EStudy.Application.Identity.Accounts;
using EStudy.Application.Site;

internal static class PlatformEndpoints
{
    internal static void MapLearningPlatform(this RouteGroupBuilder api)
    {
        api.MapAcademicDiscussions();
        MapPublic(api);
        SelfStudyEndpoints.Map(api.MapWorkspace("/demo", "Learner"));
        TeachingWorkspaceEndpoints.Map(
            api.MapWorkspace("/teacher/demo", "Teacher")
        );
        AdministrationWorkspaceEndpoints.Map(
            api.MapWorkspace("/admin/demo", "Admin")
        );
    }

    private static void MapPublic(RouteGroupBuilder api)
    {
        api.MapPost(
                "/auth/demo-register",
                async (
                    RegisterAccountRequest input,
                    IAccountAuthentication service,
                    CancellationToken ct
                ) =>
                {
                    await service.RegisterAsync(input, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("registration");

        api.MapPost(
                "/auth/demo-login",
                async (
                    AccountCredentialsRequest input,
                    IAccountAuthentication service,
                    CancellationToken ct
                ) =>
                {
                    await service.LoginAsync(input, ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("credentials");

        api.MapPost(
                "/auth/demo-trial",
                async (IAccountAuthentication service, CancellationToken ct) =>
                {
                    await service.LoginTrialAsync(ct);
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("credentials");

        api.MapGet(
            "/auth/demo-account",
            async (
                HttpContext http,
                IAccountProfile service,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return http.User.Identity?.IsAuthenticated == true
                    ? Results.Ok(
                        await service.AccountAsync(
                            http.WorkspaceAccountId(),
                            ct
                        )
                    )
                    : Results.NoContent();
            }
        );

        api.MapGet(
            "/catalog/demo-site",
            async (ISiteQueries site, CancellationToken ct) =>
                new { announcement = await site.AnnouncementAsync(ct) }
        );

        api.MapGet(
            "/catalog/demo-teachers",
            (ISiteQueries site, CancellationToken ct) =>
                site.TeacherDirectoryAsync(ct)
        );
    }
}
