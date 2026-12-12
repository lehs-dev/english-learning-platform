using EStudy.Application.Learning;

internal static class CurriculumEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var curricula = api.MapGroup("/curricula")
            .RequireAuthorization()
            .NoStore();

        curricula.MapGet(
            "",
            async (
                string? level,
                int? page,
                CurrentAccount account,
                CurriculumService useCases,
                CancellationToken ct
            ) =>
                await useCases.ListAsync(
                    await account.RequireAsync(ct),
                    level,
                    page ?? 1,
                    ct
                )
        );

        curricula.MapGet(
            "/{versionId:guid}",
            async (
                Guid versionId,
                Guid? chapter,
                CurrentAccount account,
                CurriculumService useCases,
                CancellationToken ct
            ) =>
                await useCases.DetailAsync(
                    await account.RequireAsync(ct),
                    versionId,
                    chapter,
                    ct
                )
        );

        curricula.MapGet(
            "/{versionId:guid}/chapters/{chapterId:guid}/items/{itemId:guid}/launch",
            async (
                Guid versionId,
                Guid chapterId,
                Guid itemId,
                CurrentAccount account,
                CurriculumService useCases,
                CancellationToken ct
            ) =>
                await useCases.ResolveLaunchAsync(
                    await account.RequireAsync(ct),
                    versionId,
                    chapterId,
                    itemId,
                    ct
                )
        );

        api.MapPost(
                "/curriculum-enrollments",
                async (
                    SelectLearningPathRequest input,
                    HttpContext context,
                    CurrentAccount account,
                    CurriculumService useCases,
                    CancellationToken ct
                ) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return await useCases.SelectAsync(
                        await account.RequireAsync(ct),
                        input.VersionId,
                        input.ExpectedAccountId,
                        input.ExpectedSelectionId,
                        ct
                    );
                }
            )
            .RequireAuthorization();
    }
}
