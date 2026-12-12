using EStudy.Infrastructure.AcademicDemo;
using Demo = EStudy.Infrastructure.AcademicDemo.Contracts;

internal static class AcademicEndpoints
{
    internal static void MapAcademicDemo(this RouteGroupBuilder api)
    {
        api.MapAcademicDiscussions();
        MapPublic(api);
        AcademicLearnerEndpoints.Map(api.MapWorkspace("/demo", "Learner"));
        AcademicTeacherEndpoints.Map(
            api.MapWorkspace("/teacher/demo", "Teacher")
        );
        AcademicAdminEndpoints.Map(api.MapWorkspace("/admin/demo", "Admin"));
    }

    private static void MapPublic(RouteGroupBuilder api)
    {
        api.MapPost(
                "/auth/demo-register",
                async (
                    Demo.Registration input,
                    AcademicAccounts service,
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
                    Demo.Credentials input,
                    AcademicAccounts service,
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
                async (AcademicAccounts service, CancellationToken ct) =>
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
                AcademicAccounts service,
                CancellationToken ct
            ) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return http.User.Identity?.IsAuthenticated == true
                    ? Results.Ok(
                        await service.AccountAsync(http.AcademicAccountId(), ct)
                    )
                    : Results.NoContent();
            }
        );

        api.MapGet(
            "/catalog/demo-site",
            async (AcademicSiteQueries site, CancellationToken ct) =>
                new { announcement = await site.AnnouncementAsync(ct) }
        );

        api.MapGet(
            "/catalog/demo-teachers",
            (AcademicSiteQueries site, CancellationToken ct) =>
                site.TeacherDirectoryAsync(ct)
        );
    }
}
