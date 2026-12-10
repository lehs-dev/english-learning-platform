using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.AcademicDemo;

internal static class AcademicDiscussionEndpoints
{
    internal static void MapAcademicDiscussions(this RouteGroupBuilder api)
    {
        var discussion = api.MapGroup("/lesson-discussions/{versionId:guid}/{lessonId:guid}").RequireAuthorization();
        discussion.MapGet("", async (Guid versionId, Guid lessonId, int? page, HttpContext http,
            IIdentityAccess identity, AcademicDiscussions service, CancellationToken ct) =>
            await service.ThreadsAsync(await CurrentAsync(http, identity, ct), versionId, lessonId, page ?? 1, ct));
        discussion.MapPost("", async (Guid versionId, Guid lessonId, AcademicDiscussions.NewComment input, HttpContext http,
            IIdentityAccess identity, AcademicDiscussions service, CancellationToken ct) =>
        {
            await service.AddAsync(await CurrentAsync(http, identity, ct), versionId, lessonId, input, ct);
            return Results.NoContent();
        }).RequireRateLimiting("academic-comments");
        discussion.MapPost("/{id:guid}/change", async (Guid versionId, Guid lessonId, Guid id,
            AcademicDiscussions.CommentChange input, HttpContext http, IIdentityAccess identity, AcademicDiscussions service, CancellationToken ct) =>
        {
            await service.ChangeAsync(await CurrentAsync(http, identity, ct), versionId, lessonId, id, input, ct);
            return Results.NoContent();
        }).RequireRateLimiting("academic-comments");
        discussion.MapPost("/{id:guid}/report", async (Guid versionId, Guid lessonId, Guid id,
            AcademicDiscussions.NewReport input, HttpContext http, IIdentityAccess identity, AcademicDiscussions service, CancellationToken ct) =>
        {
            await service.ReportAsync(await CurrentAsync(http, identity, ct), versionId, lessonId, id, input, ct);
            return Results.NoContent();
        }).RequireRateLimiting("report-intake");
        discussion.MapPost("/{id:guid}/hide", async (Guid versionId, Guid lessonId, Guid id,
            AcademicDiscussions.CommentModeration input, HttpContext http, IIdentityAccess identity, AcademicDiscussions service, CancellationToken ct) =>
        {
            await service.HideAsync(await CurrentAsync(http, identity, ct), versionId, lessonId, id, input, ct);
            return Results.NoContent();
        }).RequireRateLimiting("academic-comments");
        api.MapGet("/teacher/demo/discussions", async (int? page, HttpContext http, IIdentityAccess identity,
            AcademicDiscussions service, CancellationToken ct) =>
            await service.InboxAsync(await CurrentAsync(http, identity, ct), page ?? 1, ct)).RequireAuthorization();

        var queue = api.MapGroup("/admin/demo/discussion-reports").RequireAuthorization();
        queue.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            var actor = await CurrentAsync(http, http.RequestServices.GetRequiredService<IIdentityAccess>(), http.RequestAborted);
            if (actor.AccountKind != "Admin" || !actor.Has(Permissions.AdminAccess) || !actor.Has(Permissions.Review))
                return Results.Forbid();
            http.Items[typeof(Actor)] = actor;
            return await next(context);
        });
        queue.MapGet("", (HttpContext http, int? page, string? status, string? scope, AcademicDiscussions service, CancellationToken ct) =>
            service.ReportQueueAsync((Actor)http.Items[typeof(Actor)]!, page ?? 1, status, scope, ct));
        queue.MapGet("/moderators", (HttpContext http, AcademicDiscussions service, CancellationToken ct) =>
            service.ModeratorsAsync((Actor)http.Items[typeof(Actor)]!, ct));
        queue.MapPost("/{id:guid}/workflow", async (Guid id, HttpContext http, AcademicDiscussions.ReportWorkflow input,
            AcademicDiscussions service, CancellationToken ct) =>
        {
            await service.ChangeReportWorkflowAsync((Actor)http.Items[typeof(Actor)]!, id, input, ct);
            return Results.NoContent();
        });
        queue.MapPost("/{id:guid}", async (Guid id, HttpContext http, AcademicDiscussions.ReportDecision input,
            AcademicDiscussions service, CancellationToken ct) =>
        {
            await service.DecideReportAsync((Actor)http.Items[typeof(Actor)]!, id, input, ct);
            return Results.NoContent();
        });
    }

    private static async Task<Actor> CurrentAsync(HttpContext http, IIdentityAccess identity, CancellationToken ct)
    {
        http.Response.Headers.CacheControl = "no-store";
        if (!Guid.TryParse(http.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
            await identity.GetActorAsync(id, ct) is not { } actor)
            throw new UseCaseException(401, "academic.authentication_required", "Hãy đăng nhập lại.");
        if (http.Request.Headers.TryGetValue("X-EStudy-Account", out var expected) &&
            (!Guid.TryParse(expected, out var expectedId) || expectedId != id))
            throw new UseCaseException(409, "academic.account_changed", "Tài khoản đã thay đổi. Hãy tải lại trang.");
        return actor;
    }
}
