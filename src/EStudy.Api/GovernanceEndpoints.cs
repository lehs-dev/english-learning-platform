using System.Security.Claims;
using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;

internal static class GovernanceEndpoints
{
    internal static void Map(RouteGroupBuilder api)
    {
        api.MapGet(
                "/admin/roles",
                async (
                    int? page,
                    HttpContext context,
                    CurrentAccount account,
                    RoleInventoryUseCases useCases,
                    IGovernedAdminRead read,
                    CancellationToken ct
                ) =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return Results.Ok(
                        await read.ExecuteAsync(
                            Permissions.ManageRoles,
                            false,
                            async () =>
                                await useCases.ListAsync(
                                    await account.RequireAsync(ct),
                                    page ?? 1,
                                    ct
                                ),
                            ct
                        )
                    );
                }
            )
            .RequireAuthorization();

        var group = api.MapGroup("/admin/governance")
            .RequireAuthorization()
            .NoStore();

        group.MapGet(
            "/roles",
            (int? page, IGovernanceQueries queries, CancellationToken ct) =>
                queries.RolesAsync(page ?? 1, ct)
        );

        group.MapGet(
            "/accounts",
            (int? page, IGovernanceQueries queries, CancellationToken ct) =>
                queries.AccountsAsync(page ?? 1, ct)
        );

        group.MapGet(
            "/accounts/{id:guid}",
            (Guid id, IGovernanceQueries queries, CancellationToken ct) =>
                queries.AccountAsync(id, ct)
        );

        group.MapPost(
            "/accounts/{id:guid}/teacher-activation/reissue",
            (
                Guid id,
                TeacherReissueInput input,
                TeacherPartnershipUseCases service,
                CancellationToken ct
            ) => service.ReissueAsync(id, input, ct)
        );

        group.MapGet(
            "/audit",
            (int? page, IGovernanceQueries queries, CancellationToken ct) =>
                queries.AuditAsync(page ?? 1, ct)
        );

        group.MapGet(
            "/engagement/{id:guid}",
            (
                Guid id,
                int? page,
                IGovernedModeration moderation,
                CancellationToken ct
            ) => moderation.ReadAsync(id, page ?? 1, ct)
        );

        group.MapPost(
            "/engagement/{id:guid}/reverse",
            (
                Guid id,
                ReverseInput input,
                ClaimsPrincipal user,
                IGovernedModeration moderation,
                CancellationToken ct
            ) =>
            {
                ExpectAccount(user, input.ExpectedAccountId);
                return moderation.ReverseAsync(
                    id,
                    input.OriginalGrantId,
                    input.RequestId,
                    input.Reason,
                    ct
                );
            }
        );

        group.MapPost(
            "/engagement/{id:guid}/exclusion",
            (
                Guid id,
                ExclusionInput input,
                ClaimsPrincipal user,
                IGovernedModeration moderation,
                CancellationToken ct
            ) =>
            {
                ExpectAccount(user, input.ExpectedAccountId);
                return moderation.ChangeAsync(
                    id,
                    input.RequestId,
                    input.ExpectedEventId,
                    input.Exclude,
                    input.Reason,
                    ct
                );
            }
        );

        group.MapPost(
            "/roles",
            (
                RoleInput input,
                ClaimsPrincipal user,
                IGovernanceMutations mutations,
                CancellationToken ct
            ) =>
            {
                ExpectAccount(user, input.ExpectedAccountId);
                return mutations.CreateRoleAsync(
                    input.Name,
                    input.Permissions,
                    ct
                );
            }
        );

        group.MapPost(
            "/roles/{id:guid}/update",
            (
                Guid id,
                RoleInput input,
                ClaimsPrincipal user,
                IGovernanceMutations mutations,
                CancellationToken ct
            ) =>
            {
                ExpectAccount(user, input.ExpectedAccountId);
                return mutations.UpdateRoleAsync(
                    id,
                    input.Revision ?? "",
                    input.Name,
                    input.Permissions,
                    ct
                );
            }
        );

        group.MapPost(
            "/roles/{id:guid}/archive",
            (
                Guid id,
                ArchiveInput input,
                ClaimsPrincipal user,
                IGovernanceMutations mutations,
                CancellationToken ct
            ) =>
            {
                ExpectAccount(user, input.ExpectedAccountId);
                return mutations.ArchiveRoleAsync(id, input.Revision, ct);
            }
        );

        group.MapPost(
            "/accounts/{id:guid}/membership",
            (
                Guid id,
                MembershipInput input,
                ClaimsPrincipal user,
                IGovernanceMutations mutations,
                CancellationToken ct
            ) =>
            {
                ExpectAccount(user, input.ExpectedAccountId);
                return mutations.ChangeMembershipAsync(
                    id,
                    input.RoleId,
                    input.RoleRevision,
                    input.ExpectedEpoch,
                    input.Assign,
                    ct
                );
            }
        );

        group.MapPost(
            "/accounts/{id:guid}/suspension",
            (
                Guid id,
                SuspensionInput input,
                ClaimsPrincipal user,
                IGovernanceMutations mutations,
                CancellationToken ct
            ) =>
            {
                ExpectAccount(user, input.ExpectedAccountId);
                return mutations.ChangeSuspensionAsync(
                    id,
                    input.Revision,
                    input.Suspend,
                    input.Reason,
                    ct
                );
            }
        );
    }

    // A client-supplied expected account is only a stale-form precondition;
    // the transaction resolves actual actor from the server MFA proof.
    private static void ExpectAccount(ClaimsPrincipal principal, Guid expected)
    {
        if (
            expected == Guid.Empty
            || !Guid.TryParse(
                principal.FindFirstValue(ClaimTypes.NameIdentifier),
                out var id
            )
            || id != expected
        )
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Account changed; refresh and retry."
            );
    }
}
