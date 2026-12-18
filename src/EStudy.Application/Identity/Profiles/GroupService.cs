using EStudy.Application.Common;
using EStudy.Domain.Identity.Profiles;

namespace EStudy.Application.Identity.Profiles;

public sealed class GroupService(
    IPlatformSession session,
    IProfileStore profiles,
    IManagementQueries queries,
    IAdminInvitations admins,
    TimeProvider clock
)
{
    private async Task RequireAsync(Guid actor, CancellationToken ct)
    {
        await session.LockAsync("platform:groups", ct);
        await session.RequireAsync(actor, "roles.manage", ct);
    }

    public async Task<WorkGroup> ChangeAsync(
        Guid actor,
        long? id,
        string name,
        string[] codes,
        byte[]? stamp,
        CancellationToken ct
    )
    {
        await RequireAsync(actor, ct);
        var groups = await queries.GroupsAsync(ct);
        if (
            name.Trim().Length is 0 or > 120
            || groups.Any(g =>
                g.Id != id
                && string.Equals(
                    g.Name,
                    name.Trim(),
                    StringComparison.OrdinalIgnoreCase
                )
            )
            || codes
                .Except(await queries.CodesAsync(ct), StringComparer.Ordinal)
                .Any()
        )
            throw new UseCaseException(
                422,
                "validation.failed",
                "Check group details."
            );
        if (
            id is long group
            && (await queries.MembershipsAsync(actor, ct)).Contains(group)
        )
            throw new UseCaseException(
                403,
                "platform.forbidden",
                "Cannot change your own group."
            );
        var result = await queries.SaveGroupAsync(
            id,
            name.Trim(),
            codes.Distinct().Order().ToArray(),
            stamp,
            ct
        );
        session.Audit(
            actor,
            "permissions.edit",
            "Group",
            result.ToString(),
            null,
            clock.GetUtcNow().UtcDateTime
        );
        await session.SaveAsync(ct);
        if (!await admins.HasManagerAsync(ct))
            throw new UseCaseException(
                409,
                "admin.last_manager",
                "Keep an active manager."
            );
        return (await queries.GroupsAsync(ct)).Single(x => x.Id == result);
    }

    public async Task<AccountProfile> AssignAsync(
        Guid actor,
        Guid target,
        long[] ids,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await RequireAsync(actor, ct);
        if (actor == target)
            throw new UseCaseException(
                403,
                "platform.forbidden",
                "Cannot change your own permissions."
            );
        var account = await profiles.AccountAsync(target, ct);
        if (
            account?.AccountKind != "Admin"
            || ids.Except((await queries.GroupsAsync(ct)).Select(x => x.Id))
                .Any()
        )
            throw new UseCaseException(
                404,
                "content.not_found",
                "Admin or group unavailable."
            );
        PlatformConcurrency.Check(account.Stamp, stamp);
        await queries.AssignAsync(target, ids.Distinct().ToArray(), ct);
        session.Audit(
            actor,
            "permissions.assign",
            "Account",
            target.ToString(),
            null,
            clock.GetUtcNow().UtcDateTime
        );
        await session.SaveAsync(ct);
        if (!await admins.HasManagerAsync(ct))
            throw new UseCaseException(
                409,
                "admin.last_manager",
                "Keep an active manager."
            );
        return (await profiles.AccountAsync(target, ct))!;
    }
}
