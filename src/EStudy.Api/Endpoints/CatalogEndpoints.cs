using EStudy.Application.Content;

internal static class CatalogEndpoints
{
    internal static void Map(RouteGroupBuilder api)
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
                CourseCatalogService catalog,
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
                return await catalog.CatalogAsync(
                    level,
                    q,
                    page ?? 1,
                    ct,
                    topic,
                    teacher,
                    paid,
                    skill,
                    learnerId
                );
            }
        );

        api.MapGet(
            "/catalog/{id:guid}",
            (
                Guid id,
                string? topic,
                CourseCatalogService catalog,
                CancellationToken ct
            ) => catalog.PreviewAsync(id, ct, topic)
        );
    }
}
