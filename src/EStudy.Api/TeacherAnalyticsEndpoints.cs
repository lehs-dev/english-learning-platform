using EStudy.Application.Analytics;
using EStudy.Application.Common;

internal static class TeacherAnalyticsEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var teacher = api.MapGroup("/teacher/analytics").RequireAuthorization();
        teacher.AddEndpointFilter(NoStore);
        teacher.MapGet("/versions", (HttpContext ctx, int? page, TeacherAnalyticsUseCases service, CancellationToken ct) =>
        {
            ExactQuery(ctx, "page");
            return service.VersionsAsync(page ?? 1, ct);
        });
        teacher.MapGet("/versions/{id:guid}", (HttpContext ctx, Guid id, int year, int month, TeacherAnalyticsUseCases service, CancellationToken ct) =>
        {
            ExactQuery(ctx, "year", "month");
            return service.ReadAsync(id, year, month, ct);
        });
        var admin = api.MapGroup("/admin/teacher-analytics").RequireAuthorization();
        admin.AddEndpointFilter(NoStore);
        admin.MapPost("/seal", (SealAnalyticsInput input, TeacherAnalyticsUseCases service, CancellationToken ct) => service.SealAsync(input, ct));
    }
    private static async ValueTask<object?> NoStore(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    }
    private static void ExactQuery(HttpContext ctx, params string[] permitted)
    {
        if (ctx.Request.Query.Any(x => !permitted.Contains(x.Key, StringComparer.Ordinal) || x.Value.Count != 1))
            throw new UseCaseException(400, "analytics.invalid_query", "Only the fixed version and closed UTC month are supported.");
    }
}
