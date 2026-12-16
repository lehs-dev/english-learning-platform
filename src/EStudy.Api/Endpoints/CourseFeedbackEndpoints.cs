using EStudy.Application.Feedback;

internal static class CourseFeedbackEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var publicRating = api.MapGroup("/catalog/{versionId:guid}/rating")
            .NoStore();

        publicRating.MapGet(
            "",
            (
                Guid versionId,
                CourseFeedbackRatingService service,
                CancellationToken ct
            ) => service.RatingAsync(versionId, ct)
        );

        var own = api.MapGroup("/feedback").RequireAuthorization().NoStore();

        own.MapGet(
            "/courses/{versionId:guid}",
            (
                Guid versionId,
                CourseFeedbackRatingService service,
                CancellationToken ct
            ) => service.OwnAsync(versionId, ct)
        );

        own.MapPost(
                "/courses/{versionId:guid}/review",
                (
                    Guid versionId,
                    ReviewInput input,
                    CourseFeedbackRatingService service,
                    CancellationToken ct
                ) => service.ReviewAsync(versionId, input, ct)
            )
            .RequireRateLimiting("course-review");

        own.MapPost(
                "/courses/{versionId:guid}/report",
                (
                    Guid versionId,
                    ReportInput input,
                    ReportIntakeService service,
                    CancellationToken ct
                ) => service.ReportAsync(versionId, false, input, ct)
            )
            .RequireRateLimiting("report-intake");

        own.MapPost(
                "/relationships/{id:guid}/dispute",
                (
                    Guid id,
                    ReportInput input,
                    ReportIntakeService service,
                    CancellationToken ct
                ) => service.ReportAsync(id, true, input, ct)
            )
            .RequireRateLimiting("report-intake");

        own.MapGet(
            "/reports",
            (int? page, ReportIntakeService service, CancellationToken ct) =>
                service.OwnReportsAsync(page ?? 1, ct)
        );

        var teacher = api.MapGroup("/teacher/feedback")
            .RequireAuthorization()
            .NoStore();

        teacher
            .MapPost(
                "/relationships/{id:guid}/dispute",
                (
                    Guid id,
                    ReportInput input,
                    ReportIntakeService service,
                    CancellationToken ct
                ) => service.ReportAsync(id, true, input, ct)
            )
            .RequireRateLimiting("report-intake");

        teacher.MapGet(
            "/reports",
            (int? page, ReportIntakeService service, CancellationToken ct) =>
                service.OwnReportsAsync(page ?? 1, ct)
        );

        var admin = api.MapGroup("/admin/reports")
            .RequireAuthorization()
            .NoStore();

        admin.MapGet(
            "",
            (
                int? page,
                string? stage,
                ReportModerationService service,
                CancellationToken ct
            ) => service.QueueAsync(page ?? 1, stage, ct)
        );

        admin.MapGet(
            "/{id:guid}",
            (Guid id, ReportModerationService service, CancellationToken ct) =>
                service.DetailAsync(id, ct)
        );

        admin.MapPost(
            "/{id:guid}/decision",
            (
                Guid id,
                ModerationInput input,
                ReportModerationService service,
                CancellationToken ct
            ) => service.DecideAsync(id, input, ct)
        );
    }
}
