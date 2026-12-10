using EStudy.Application.Governance;

internal static class CourseFeedbackEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var publicRating = api.MapGroup("/catalog/{versionId:guid}/rating");
        NoStore(publicRating);
        publicRating.MapGet("", (Guid versionId, ICourseFeedback service, CancellationToken ct) => service.RatingAsync(versionId, ct));
        var own = api.MapGroup("/feedback").RequireAuthorization();
        NoStore(own);
        own.MapGet("/courses/{versionId:guid}", (Guid versionId, ICourseFeedback service, CancellationToken ct) => service.OwnAsync(versionId, ct));
        own.MapPost("/courses/{versionId:guid}/review", (Guid versionId, ReviewInput input, ICourseFeedback service, CancellationToken ct) => service.ReviewAsync(versionId, input, ct)).RequireRateLimiting("course-review");
        own.MapPost("/courses/{versionId:guid}/report", (Guid versionId, ReportInput input, ICourseFeedback service, CancellationToken ct) => service.ReportAsync(versionId, false, input, ct)).RequireRateLimiting("report-intake");
        own.MapPost("/relationships/{id:guid}/dispute", (Guid id, ReportInput input, ICourseFeedback service, CancellationToken ct) => service.ReportAsync(id, true, input, ct)).RequireRateLimiting("report-intake");
        own.MapGet("/reports", (int? page, ICourseFeedback service, CancellationToken ct) => service.OwnReportsAsync(page ?? 1, ct));
        var teacher = api.MapGroup("/teacher/feedback").RequireAuthorization();
        NoStore(teacher);
        teacher.MapPost("/relationships/{id:guid}/dispute", (Guid id, ReportInput input, ICourseFeedback service, CancellationToken ct) => service.ReportAsync(id, true, input, ct)).RequireRateLimiting("report-intake");
        teacher.MapGet("/reports", (int? page, ICourseFeedback service, CancellationToken ct) => service.OwnReportsAsync(page ?? 1, ct));
        var admin = api.MapGroup("/admin/reports").RequireAuthorization();
        NoStore(admin);
        admin.MapGet("", (int? page, string? stage, ICourseFeedback service, CancellationToken ct) => service.QueueAsync(page ?? 1, stage, ct));
        admin.MapGet("/{id:guid}", (Guid id, ICourseFeedback service, CancellationToken ct) => service.DetailAsync(id, ct));
        admin.MapPost("/{id:guid}/decision", (Guid id, ModerationInput input, ICourseFeedback service, CancellationToken ct) => service.DecideAsync(id, input, ct));
    }
    private static void NoStore(RouteGroupBuilder group) => group.AddEndpointFilter(async (context, next) =>
    {
        context.HttpContext.Response.Headers.CacheControl = "no-store";
        return await next(context);
    });
}
