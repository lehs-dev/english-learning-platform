using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using Microsoft.EntityFrameworkCore;

internal static class WorkspaceAccess
{
    internal const string AccountChanged =
        "Tài khoản đã thay đổi. Hãy tải lại trang.";

    internal static Guid WorkspaceAccountId(this HttpContext http) =>
        Guid.TryParse(
            http.User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id
        )
            ? id
            : throw AuthenticationRequired();

    internal static UseCaseException AuthenticationRequired() =>
        new(401, "academic.authentication_required", "Hãy đăng nhập lại.");

    internal static Actor WorkspaceActor(this HttpContext http) =>
        http.Features.Get<Actor>() ?? throw AuthenticationRequired();

    internal static bool MatchesExpectedAccount(
        this HttpContext http,
        Guid id
    ) =>
        !http.Request.Headers.TryGetValue("X-EStudy-Account", out var expected)
        || (
            Guid.TryParse(expected.ToString(), out var expectedId)
            && id == expectedId
        );

    internal static RouteGroupBuilder MapWorkspace(
        this RouteGroupBuilder api,
        string path,
        string kind
    ) =>
        api.MapGroup(path)
            .RequireAuthorization()
            .AddEndpointFilter(
                async (context, next) =>
                {
                    var http = context.HttpContext;
                    var id = http.WorkspaceAccountId();
                    var identity =
                        http.RequestServices.GetRequiredService<IIdentityAccess>();
                    var actor = await identity.GetActorAsync(
                        id,
                        http.RequestAborted
                    );
                    if (actor is null)
                        return Results.Unauthorized();
                    if (
                        actor.AccountKind != kind
                        || (
                            kind == "Admin"
                            && !actor.Has(Permissions.AdminAccess)
                        )
                    )
                        return Results.Forbid();
                    if (!http.MatchesExpectedAccount(id))
                        return Results.Conflict(new { title = AccountChanged });

                    http.Features.Set(actor);
                    try
                    {
                        return await next(context);
                    }
                    catch (DbUpdateConcurrencyException)
                    {
                        return Results.Conflict(
                            new { title = "Dữ liệu đã thay đổi. Hãy tải lại." }
                        );
                    }
                }
            );
}
