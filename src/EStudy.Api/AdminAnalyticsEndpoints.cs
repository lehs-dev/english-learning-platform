using EStudy.Application.Analytics;
using EStudy.Application.Common;

internal static class AdminAnalyticsEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
                "/admin/analytics",
                (
                    HttpContext ctx,
                    IAdminAnalytics service,
                    CancellationToken ct
                ) =>
                {
                    ctx.Response.Headers.CacheControl = "no-store";
                    var query = ctx.Request.Query;

                    if (
                        query.Any(x =>
                            x.Key is not ("preset" or "from" or "to")
                            || x.Value.Count != 1
                        )
                    )
                        throw new UseCaseException(
                            400,
                            "analytics.invalid_query",
                            "Only the UTC window may be selected."
                        );
                    string? Read(string key) =>
                        query.TryGetValue(key, out var value)
                            ? value.ToString()
                            : null;
                    return service.ReadAsync(
                        Read("preset"),
                        Read("from"),
                        Read("to"),
                        ct
                    );
                }
            )
            .RequireAuthorization();
    }
}
