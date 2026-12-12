using EStudy.Application.Learning;

internal static class ProgressEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var progress = api.MapGroup("/progress")
            .RequireAuthorization()
            .NoStore();

        progress.MapGet(
            "",
            async (
                CurrentAccount account,
                ProgressUseCases useCases,
                CancellationToken ct,
                int page = 1,
                int pageSize = ProgressUseCases.DefaultPageSize
            ) =>
                await useCases.EnrollmentsAsync(
                    await account.RequireAsync(ct),
                    page,
                    pageSize,
                    ct
                )
        );

        progress.MapGet(
            "/{id:guid}/lessons",
            async (
                Guid id,
                CurrentAccount account,
                ProgressUseCases useCases,
                CancellationToken ct,
                int page = 1,
                int pageSize = ProgressUseCases.DefaultPageSize
            ) =>
                await useCases.LessonsAsync(
                    await account.RequireAsync(ct),
                    id,
                    page,
                    pageSize,
                    ct
                )
        );

        progress.MapGet(
            "/{id:guid}/summary",
            async (
                Guid id,
                CurrentAccount account,
                ProgressUseCases useCases,
                CancellationToken ct
            ) =>
                await useCases.CourseSummaryAsync(
                    await account.RequireAsync(ct),
                    id,
                    ct
                )
        );

        progress.MapGet(
            "/{id:guid}/activity",
            async (
                Guid id,
                CurrentAccount account,
                ProgressUseCases useCases,
                CancellationToken ct,
                int page = 1,
                int pageSize = ProgressUseCases.DefaultPageSize
            ) =>
                await useCases.ActivityAsync(
                    await account.RequireAsync(ct),
                    id,
                    page,
                    pageSize,
                    ct
                )
        );

        api.MapGet(
                "/learner-home",
                async (
                    HttpContext context,
                    CurrentAccount account,
                    LearnerHomeUseCases useCases,
                    CancellationToken ct
                ) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return await useCases.GetAsync(
                        await account.RequireAsync(ct),
                        ct
                    );
                }
            )
            .RequireAuthorization();
    }
}
