using EStudy.Application.Content;

internal static class CatalogEndpoints
{
    internal static void Map(RouteGroupBuilder api, bool academicDemo)
    {
        api.MapGet(
            "/catalog",
            async (
                string? level,
                string? q,
                string? topic,
                int? page,
                Guid? teacher,
                bool? paid,
                string? skill,
                bool? excludeEnrolled,
                HttpContext context,
                CurrentAccount account,
                CourseCatalogQueries catalog,
                CancellationToken ct
            ) =>
            {
                Guid? learnerId = null;

                if (excludeEnrolled == true)
                {
                    context.Response.Headers.CacheControl = "private, no-store";

                    if (
                        context.User.Identity?.IsAuthenticated == true
                        && await account.RequireAsync(ct)
                            is { AccountKind: "Learner" } actor
                    )
                        learnerId = actor.Id;
                }
                var result = await catalog.CatalogAsync(
                    level,
                    q,
                    page ?? 1,
                    ct,
                    topic,
                    teacher,
                    academicDemo ? null : paid,
                    skill,
                    learnerId
                );
                return academicDemo
                    ? result with
                    {
                        Items = result
                            .Items.Select(course =>
                                course with
                                {
                                    PriceVnd = 0,
                                }
                            )
                            .ToArray(),
                    }
                    : result;
            }
        );

        api.MapGet(
            "/catalog/{id:guid}",
            async (
                Guid id,
                string? topic,
                CourseCatalogQueries catalog,
                CancellationToken ct
            ) =>
            {
                var preview = await catalog.PreviewAsync(id, ct, topic);
                return academicDemo ? preview with { PriceVnd = 0 } : preview;
            }
        );
    }
}
