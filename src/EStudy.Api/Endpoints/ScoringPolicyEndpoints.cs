using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Learning;

internal static class ScoringPolicyEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin/scoring-policies")
            .RequireAuthorization();

        group.MapGet(
            "",
            (
                HttpContext ctx,
                ScoringPolicyService service,
                CancellationToken ct
            ) =>
            {
                ctx.Response.Headers.CacheControl = "no-store";
                var query = ctx.Request.Query;

                if (
                    query.Any(x => x.Key != "page" || x.Value.Count != 1)
                    || query.TryGetValue("page", out var value)
                        && !int.TryParse(value.ToString(), out _)
                )
                    throw new UseCaseException(
                        400,
                        "policy.invalid_page",
                        "Invalid page."
                    );
                return service.ListAsync(
                    query.TryGetValue("page", out var page)
                        ? int.Parse(page.ToString())
                        : 1,
                    ct
                );
            }
        );

        group.MapPost(
            "/drafts",
            (
                HttpContext ctx,
                JsonElement input,
                ScoringPolicyService service,
                CancellationToken ct
            ) =>
            {
                ctx.Response.Headers.CacheControl = "no-store";
                return service.ChangeAsync(
                    "create",
                    null,
                    ScoringPolicyInput.Parse(input, "create"),
                    ct
                );
            }
        );

        group.MapPost(
            "/{id:guid}/{operation}",
            (
                HttpContext ctx,
                Guid id,
                string operation,
                JsonElement input,
                ScoringPolicyService service,
                CancellationToken ct
            ) =>
            {
                ctx.Response.Headers.CacheControl = "no-store";

                if (operation is not ("edit" or "approve" or "activate"))
                    throw new UseCaseException(
                        404,
                        "policy.not_found",
                        "Operation not found."
                    );
                return service.ChangeAsync(
                    operation,
                    id,
                    ScoringPolicyInput.Parse(input, operation),
                    ct
                );
            }
        );
    }
}
