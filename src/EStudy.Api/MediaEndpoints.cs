using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Media;

internal static class MediaEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var studio = api.MapGroup("/studio/media").RequireAuthorization();
        studio.AddEndpointFilter(NoStore);
        studio.MapGet("/enabled", async (ClaimsPrincipal principal, IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            new { enabled = await service.EnabledAsync(await ActorAsync(principal, identity, ct), ct) });
        studio.MapPost("", async (HttpContext ctx, ClaimsPrincipal principal, Guid expectedAccountId, Guid requestId,
            bool? ownsRights, string? attribution, IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            await service.UploadAsync(await ActorAsync(principal, identity, ct), expectedAccountId, requestId,
                ctx.Request.ContentType, ctx.Request.Body, new(ownsRights == true, attribution), ct))
            .RequireRateLimiting("development-upload");
        studio.MapPost("/{id:guid}/scan", async (Guid id, MediaRevisionInput input, ClaimsPrincipal principal, IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            await service.ScanAsync(await ActorAsync(principal, identity, ct), id, input, ct));
        studio.MapGet("/{id:guid}/content", async (Guid id, ClaimsPrincipal principal, IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            File(await service.OwnerContentAsync(await ActorAsync(principal, identity, ct), id, ct)));

        var attachment = api.MapGroup("/studio/courses/{versionId:guid}/video").RequireAuthorization();
        attachment.AddEndpointFilter(NoStore);
        attachment.MapPost("/{blockId:guid}", async (Guid versionId, Guid blockId, VideoAttachInput input, ClaimsPrincipal principal, IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            await service.AttachAsync(await ActorAsync(principal, identity, ct), versionId, blockId, input, ct));
        attachment.MapPost("/{blockId:guid}/detach", async (Guid versionId, Guid blockId, MediaRevisionInput input, ClaimsPrincipal principal,
            IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            await service.DetachAsync(await ActorAsync(principal, identity, ct), versionId, blockId, input, ct));
        api.MapPost("/studio/courses/{versionId:guid}/lessons/{lessonId:guid}/media/{blockId:guid}",
            async (Guid versionId, Guid lessonId, Guid blockId, VideoAttachInput input, ClaimsPrincipal principal,
                IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
                await service.AddLessonMediaAsync(await ActorAsync(principal, identity, ct), versionId, lessonId, blockId, input, ct))
            .RequireAuthorization().AddEndpointFilter(NoStore);
        var admin = api.MapGroup("/admin/media").RequireAuthorization();
        admin.AddEndpointFilter(NoStore);
        admin.MapPost("/{id:guid}/quarantine", (Guid id, MediaQuarantineInput input, IStudyMedia service, CancellationToken ct) => service.QuarantineAsync(id, input, ct));
        var review = api.MapGroup("/admin/courses/{versionId:guid}/video").RequireAuthorization();
        review.AddEndpointFilter(NoStore);
        review.MapGet("/{blockId:guid}/{slot}", async (Guid versionId, Guid blockId, string slot, ClaimsPrincipal principal,
            IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            File(await service.ReviewerContentAsync(await ActorAsync(principal, identity, ct), versionId, blockId, slot, ct)));
        var playback = api.MapGroup("/sessions/{sessionId:guid}/video/{blockId:guid}").RequireAuthorization();
        playback.AddEndpointFilter(NoStore);
        playback.MapGet("", async (Guid sessionId, Guid blockId, ClaimsPrincipal principal, IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            await service.PlaybackAsync(await ActorAsync(principal, identity, ct), sessionId, blockId, ct));
        playback.MapGet("/{slot}", async (Guid sessionId, Guid blockId, string slot, ClaimsPrincipal principal, IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
            File(await service.SessionContentAsync(await ActorAsync(principal, identity, ct), sessionId, blockId, slot, ct)));
        var quiz = api.MapGroup("").RequireAuthorization();
        quiz.AddEndpointFilter(NoStore);
        quiz.MapGet("/studio/courses/{versionId:guid}/lessons/{lessonId:guid}/preview/quiz/{blockId:guid}/{questionId}/audio",
            async (Guid versionId, Guid lessonId, Guid revision, Guid blockId, string questionId, ClaimsPrincipal principal,
                IIdentityAccess identity, IStudyMedia service, CancellationToken ct) =>
                File(await service.DraftQuizAudioAsync(await ActorAsync(principal, identity, ct), versionId, lessonId, revision, blockId, questionId, ct)));
        quiz.MapGet("/admin/courses/{versionId:guid}/quiz/{blockId:guid}/{questionId}/audio",
            async (Guid versionId, Guid blockId, string questionId, ClaimsPrincipal principal, IIdentityAccess identity,
                IStudyMedia service, CancellationToken ct) =>
                File(await service.ReviewerQuizAudioAsync(await ActorAsync(principal, identity, ct), versionId, blockId, questionId, ct)));
        quiz.MapGet("/sessions/{sessionId:guid}/quiz/{blockId:guid}/{questionId}/audio",
            async (Guid sessionId, Guid blockId, string questionId, ClaimsPrincipal principal, IIdentityAccess identity,
                IStudyMedia service, CancellationToken ct) =>
                File(await service.SessionQuizAudioAsync(await ActorAsync(principal, identity, ct), sessionId, blockId, questionId, ct)));
    }

    private static IResult File(MediaBytes bytes) =>
        Results.File(bytes.Content, bytes.MimeType, enableRangeProcessing:
            bytes.MimeType.StartsWith("video/", StringComparison.Ordinal) || bytes.MimeType.StartsWith("audio/", StringComparison.Ordinal));
    private static async ValueTask<object?> NoStore(EndpointFilterInvocationContext ctx, EndpointFilterDelegate next)
    {
        ctx.HttpContext.Response.Headers.CacheControl = "private, no-store";
        ctx.HttpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
        return await next(ctx);
    }
    private static async Task<Actor> ActorAsync(ClaimsPrincipal principal, IIdentityAccess identity, CancellationToken ct)
    {
        if (Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
            await identity.GetActorAsync(id, ct) is { } actor)
            return actor;
        throw new UseCaseException(401, "identity.invalid_session", "Sign in again.");
    }
}
