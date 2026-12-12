using EStudy.Application.Engagement;

internal static class EngagementEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
                "/leaderboard",
                async (
                    string? period,
                    int? page,
                    HttpContext http,
                    CurrentAccount account,
                    LeaderboardUseCases useCases,
                    CancellationToken ct
                ) =>
                {
                    http.Response.Headers.CacheControl = "no-store";
                    return await useCases.GetAsync(
                        await account.RequireAsync(ct),
                        period,
                        page ?? 1,
                        ct
                    );
                }
            )
            .RequireAuthorization();

        api.MapPost(
                "/study-day/check-in",
                async (
                    HttpContext context,
                    CurrentAccount account,
                    StudyDayCheckInInput input,
                    StudyDayCheckInUseCases useCases,
                    CancellationToken ct
                ) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return await useCases.CheckInAsync(
                        await account.RequireAsync(ct),
                        input,
                        ct
                    );
                }
            )
            .RequireAuthorization();

        var dailyPlan = api.MapGroup("/daily-plan")
            .RequireAuthorization()
            .NoStore();

        dailyPlan.MapGet(
            "",
            async (
                DateOnly? date,
                CurrentAccount account,
                DailyPlanUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.GetAsync(
                    await account.RequireAsync(ct),
                    date,
                    ct
                )
        );

        dailyPlan.MapPost(
            "/materialize",
            async (
                DailyPlanInput input,
                CurrentAccount account,
                DailyPlanUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ChangeAsync(
                    await account.RequireAsync(ct),
                    input,
                    false,
                    ct
                )
        );

        dailyPlan.MapPost(
            "/regenerate",
            async (
                DailyPlanInput input,
                CurrentAccount account,
                DailyPlanUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ChangeAsync(
                    await account.RequireAsync(ct),
                    input,
                    true,
                    ct
                )
        );

        dailyPlan.MapGet(
            "/{planId:guid}/tasks/{taskId:guid}",
            async (
                Guid planId,
                Guid taskId,
                CurrentAccount account,
                DailyPlanUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.ResolveAsync(
                    await account.RequireAsync(ct),
                    planId,
                    taskId,
                    ct
                )
        );
    }
}
