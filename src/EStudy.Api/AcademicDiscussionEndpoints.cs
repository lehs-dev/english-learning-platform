using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.AcademicDemo;
using Demo = EStudy.Infrastructure.AcademicDemo.Contracts;

internal static class AcademicDiscussionEndpoints
{
    internal static void MapAcademicDiscussions(this RouteGroupBuilder api)
    {
        var discussion = api.MapGroup(
                "/lesson-discussions/{versionId:guid}/{lessonId:guid}"
            )
            .RequireAuthorization();

        discussion.MapGet(
            "",
            async (
                Guid versionId,
                Guid lessonId,
                int? page,
                HttpContext http,
                CurrentAccount account,
                AcademicDiscussions service,
                CancellationToken ct
            ) =>
                await service.ThreadsAsync(
                    await CurrentAsync(http, account, ct),
                    versionId,
                    lessonId,
                    page ?? 1,
                    ct
                )
        );

        discussion
            .MapPost(
                "",
                async (
                    Guid versionId,
                    Guid lessonId,
                    Demo.NewComment input,
                    HttpContext http,
                    CurrentAccount account,
                    AcademicDiscussions service,
                    CancellationToken ct
                ) =>
                {
                    await service.AddAsync(
                        await CurrentAsync(http, account, ct),
                        versionId,
                        lessonId,
                        input,
                        ct
                    );
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("academic-comments");

        discussion
            .MapPost(
                "/{id:guid}/change",
                async (
                    Guid versionId,
                    Guid lessonId,
                    Guid id,
                    Demo.CommentChange input,
                    HttpContext http,
                    CurrentAccount account,
                    AcademicDiscussions service,
                    CancellationToken ct
                ) =>
                {
                    await service.ChangeAsync(
                        await CurrentAsync(http, account, ct),
                        versionId,
                        lessonId,
                        id,
                        input,
                        ct
                    );
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("academic-comments");

        discussion
            .MapPost(
                "/{id:guid}/report",
                async (
                    Guid versionId,
                    Guid lessonId,
                    Guid id,
                    Demo.NewReport input,
                    HttpContext http,
                    CurrentAccount account,
                    AcademicDiscussions service,
                    CancellationToken ct
                ) =>
                {
                    await service.ReportAsync(
                        await CurrentAsync(http, account, ct),
                        versionId,
                        lessonId,
                        id,
                        input,
                        ct
                    );
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("report-intake");

        discussion
            .MapPost(
                "/{id:guid}/hide",
                async (
                    Guid versionId,
                    Guid lessonId,
                    Guid id,
                    Demo.CommentModeration input,
                    HttpContext http,
                    CurrentAccount account,
                    AcademicDiscussions service,
                    CancellationToken ct
                ) =>
                {
                    await service.HideAsync(
                        await CurrentAsync(http, account, ct),
                        versionId,
                        lessonId,
                        id,
                        input,
                        ct
                    );
                    return Results.NoContent();
                }
            )
            .RequireRateLimiting("academic-comments");

        api.MapGet(
                "/teacher/demo/discussions",
                async (
                    int? page,
                    HttpContext http,
                    CurrentAccount account,
                    AcademicDiscussions service,
                    CancellationToken ct
                ) =>
                    await service.InboxAsync(
                        await CurrentAsync(http, account, ct),
                        page ?? 1,
                        ct
                    )
            )
            .RequireAuthorization();

        var queue = api.MapGroup("/admin/demo/discussion-reports")
            .RequireAuthorization();
        queue.AddEndpointFilter(
            async (context, next) =>
            {
                var http = context.HttpContext;
                var actor = await CurrentAsync(
                    http,
                    http.RequestServices.GetRequiredService<CurrentAccount>(),
                    http.RequestAborted
                );

                if (
                    actor.AccountKind != "Admin"
                    || !actor.Has(Permissions.AdminAccess)
                    || !actor.Has(Permissions.Review)
                )
                    return Results.Forbid();
                http.Features.Set(actor);
                return await next(context);
            }
        );

        queue.MapGet(
            "",
            (
                HttpContext http,
                int? page,
                string? status,
                string? scope,
                AcademicDiscussions service,
                CancellationToken ct
            ) =>
                service.ReportQueueAsync(
                    http.AcademicActor(),
                    page ?? 1,
                    status,
                    scope,
                    ct
                )
        );

        queue.MapGet(
            "/moderators",
            (
                HttpContext http,
                AcademicDiscussions service,
                CancellationToken ct
            ) => service.ModeratorsAsync(http.AcademicActor(), ct)
        );

        queue.MapPost(
            "/{id:guid}/workflow",
            async (
                Guid id,
                HttpContext http,
                Demo.ReportWorkflow input,
                AcademicDiscussions service,
                CancellationToken ct
            ) =>
            {
                await service.ChangeReportWorkflowAsync(
                    http.AcademicActor(),
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );

        queue.MapPost(
            "/{id:guid}",
            async (
                Guid id,
                HttpContext http,
                Demo.ReportDecision input,
                AcademicDiscussions service,
                CancellationToken ct
            ) =>
            {
                await service.DecideReportAsync(
                    http.AcademicActor(),
                    id,
                    input,
                    ct
                );
                return Results.NoContent();
            }
        );
    }

    private static async Task<Actor> CurrentAsync(
        HttpContext http,
        CurrentAccount account,
        CancellationToken ct
    )
    {
        http.Response.Headers.CacheControl = "no-store";
        var actor = await account.FindAsync(ct)
            ?? throw AcademicAccess.AuthenticationRequired();

        if (!http.MatchesExpectedAccount(actor.Id))
            throw new UseCaseException(
                409,
                "academic.account_changed",
                AcademicAccess.AccountChanged
            );
        return actor;
    }
}
