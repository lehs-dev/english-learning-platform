using EStudy.Application.Media;

internal static class MediaEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var studio = api.MapGroup("/studio/media").RequireAuthorization();
        studio.AddEndpointFilter(NoStore);

        studio.MapGet(
            "/enabled",
            async (
                CurrentAccount account,
                MediaAssetService service,
                CancellationToken ct
            ) =>
                new StudioMediaAvailabilityResponse(
                    await service.EnabledAsync(
                        await account.RequireAsync(ct),
                        ct
                    )
                )
        );

        studio
            .MapPost(
                "",
                async (
                    HttpContext ctx,
                    Guid expectedAccountId,
                    Guid requestId,
                    bool? ownsRights,
                    string? attribution,
                    CurrentAccount account,
                    MediaAssetService service,
                    CancellationToken ct
                ) =>
                    await service.UploadAsync(
                        await account.RequireAsync(ct),
                        expectedAccountId,
                        requestId,
                        ctx.Request.ContentType,
                        ctx.Request.Body,
                        new(ownsRights == true, attribution),
                        ct
                    )
            )
            .RequireRateLimiting("development-upload");

        studio.MapPost(
            "/{id:guid}/scan",
            async (
                Guid id,
                MediaRevisionInput input,
                CurrentAccount account,
                MediaAssetService service,
                CancellationToken ct
            ) =>
                await service.ScanAsync(
                    await account.RequireAsync(ct),
                    id,
                    input,
                    ct
                )
        );

        studio.MapGet(
            "/{id:guid}/content",
            async (
                Guid id,
                CurrentAccount account,
                MediaAssetService service,
                CancellationToken ct
            ) =>
                File(
                    await service.OwnerContentAsync(
                        await account.RequireAsync(ct),
                        id,
                        ct
                    )
                )
        );

        var attachment = api.MapGroup("/studio/courses/{versionId:guid}/video")
            .RequireAuthorization();
        attachment.AddEndpointFilter(NoStore);

        attachment.MapPost(
            "/{blockId:guid}",
            async (
                Guid versionId,
                Guid blockId,
                VideoAttachInput input,
                CurrentAccount account,
                CourseMediaAuthoringService service,
                CancellationToken ct
            ) =>
                await service.AttachAsync(
                    await account.RequireAsync(ct),
                    versionId,
                    blockId,
                    input,
                    ct
                )
        );

        attachment.MapPost(
            "/{blockId:guid}/detach",
            async (
                Guid versionId,
                Guid blockId,
                MediaRevisionInput input,
                CurrentAccount account,
                CourseMediaAuthoringService service,
                CancellationToken ct
            ) =>
                await service.DetachAsync(
                    await account.RequireAsync(ct),
                    versionId,
                    blockId,
                    input,
                    ct
                )
        );

        api.MapPost(
                "/studio/courses/{versionId:guid}/lessons/{lessonId:guid}/media/{blockId:guid}",
                async (
                    Guid versionId,
                    Guid lessonId,
                    Guid blockId,
                    VideoAttachInput input,
                    CurrentAccount account,
                    CourseMediaAuthoringService service,
                    CancellationToken ct
                ) =>
                    await service.AddLessonMediaAsync(
                        await account.RequireAsync(ct),
                        versionId,
                        lessonId,
                        blockId,
                        input,
                        ct
                    )
            )
            .RequireAuthorization()
            .AddEndpointFilter(NoStore);

        var admin = api.MapGroup("/admin/media").RequireAuthorization();
        admin.AddEndpointFilter(NoStore);

        admin.MapPost(
            "/{id:guid}/quarantine",
            (
                Guid id,
                MediaQuarantineInput input,
                MediaAssetService service,
                CancellationToken ct
            ) => service.QuarantineAsync(id, input, ct)
        );

        var review = api.MapGroup("/admin/courses/{versionId:guid}/video")
            .RequireAuthorization();
        review.AddEndpointFilter(NoStore);

        review.MapGet(
            "/{blockId:guid}/{slot}",
            async (
                Guid versionId,
                Guid blockId,
                string slot,
                CurrentAccount account,
                EditorialMediaService service,
                CancellationToken ct
            ) =>
                File(
                    await service.ReviewerContentAsync(
                        await account.RequireAsync(ct),
                        versionId,
                        blockId,
                        slot,
                        ct
                    )
                )
        );

        var playback = api.MapGroup(
                "/sessions/{sessionId:guid}/video/{blockId:guid}"
            )
            .RequireAuthorization();
        playback.AddEndpointFilter(NoStore);

        playback.MapGet(
            "",
            async (
                Guid sessionId,
                Guid blockId,
                CurrentAccount account,
                SessionMediaService service,
                CancellationToken ct
            ) =>
                await service.PlaybackAsync(
                    await account.RequireAsync(ct),
                    sessionId,
                    blockId,
                    ct
                )
        );

        playback.MapGet(
            "/{slot}",
            async (
                Guid sessionId,
                Guid blockId,
                string slot,
                CurrentAccount account,
                SessionMediaService service,
                CancellationToken ct
            ) =>
                File(
                    await service.SessionContentAsync(
                        await account.RequireAsync(ct),
                        sessionId,
                        blockId,
                        slot,
                        ct
                    )
                )
        );

        var quiz = api.MapGroup("").RequireAuthorization();
        quiz.AddEndpointFilter(NoStore);

        quiz.MapGet(
            "/studio/courses/{versionId:guid}/lessons/{lessonId:guid}/preview/quiz/{blockId:guid}/{questionId}/audio",
            async (
                Guid versionId,
                Guid lessonId,
                Guid revision,
                Guid blockId,
                string questionId,
                CurrentAccount account,
                CourseMediaAuthoringService service,
                CancellationToken ct
            ) =>
                File(
                    await service.DraftQuizAudioAsync(
                        await account.RequireAsync(ct),
                        versionId,
                        lessonId,
                        revision,
                        blockId,
                        questionId,
                        ct
                    )
                )
        );

        quiz.MapGet(
            "/admin/courses/{versionId:guid}/quiz/{blockId:guid}/{questionId}/audio",
            async (
                Guid versionId,
                Guid blockId,
                string questionId,
                CurrentAccount account,
                EditorialMediaService service,
                CancellationToken ct
            ) =>
                File(
                    await service.ReviewerQuizAudioAsync(
                        await account.RequireAsync(ct),
                        versionId,
                        blockId,
                        questionId,
                        ct
                    )
                )
        );

        quiz.MapGet(
            "/sessions/{sessionId:guid}/quiz/{blockId:guid}/{questionId}/audio",
            async (
                Guid sessionId,
                Guid blockId,
                string questionId,
                CurrentAccount account,
                SessionMediaService service,
                CancellationToken ct
            ) =>
                File(
                    await service.SessionQuizAudioAsync(
                        await account.RequireAsync(ct),
                        sessionId,
                        blockId,
                        questionId,
                        ct
                    )
                )
        );
    }

    private static IResult File(MediaBytes bytes) =>
        Results.File(
            bytes.Content,
            bytes.MimeType,
            enableRangeProcessing: bytes.MimeType.StartsWith(
                "video/",
                StringComparison.Ordinal
            ) || bytes.MimeType.StartsWith("audio/", StringComparison.Ordinal)
        );

    private static async ValueTask<object?> NoStore(
        EndpointFilterInvocationContext ctx,
        EndpointFilterDelegate next
    )
    {
        ctx.HttpContext.Response.Headers.CacheControl = "private, no-store";
        ctx.HttpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return await next(ctx);
    }
}
