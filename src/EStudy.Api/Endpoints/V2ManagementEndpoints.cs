using EStudy.Application.Classroom;
using EStudy.Application.Identity.Profiles;
using EStudy.Domain.Identity.Profiles;
using static V2Call;

internal static class V2ManagementEndpoints
{
    private static IManagementQueries Q(V2Call c) =>
        c.Get<IManagementQueries>();

    private static object Group(WorkGroup x) =>
        new
        {
            groupId = Str(x.Id),
            x.Name,
            x.Permissions,
            x.Stamp,
        };

    internal static async Task<object> Account(V2Call c, AccountProfile x) =>
        new
        {
            x.UserId,
            x.DisplayName,
            x.Handle,
            x.PublicCode,
            x.AccountKind,
            x.State,
            groupIds = (await Q(c).MembershipsAsync(x.UserId, c.Ct)).Select(g =>
                Str(g)
            ),
            x.Stamp,
        };

    private static async Task<object?> Application(V2Call c, TeacherProfile? t)
    {
        if (t == null)
            return null;
        var p = await c.Get<IProfileStore>().AccountAsync(t.UserId, c.Ct)
            ?? throw Missing();
        return new
        {
            t.UserId,
            t.Education,
            bio = t.Bio ?? "",
            credentialAssetIds = (
                await Q(c).CredentialsAsync(t.UserId, c.Ct)
            ).Select(id => Str(id)),
            t.State,
            t.Reason,
            decidedAt = Utc(t.DecidedAt),
            t.Stamp,
            p.DisplayName,
            p.AvatarUrl,
        };
    }

    private static async Task<object?> Save(V2Call c, bool update)
    {
        if (!update)
            c.Status = 201;
        return Group(
            await c.Get<GroupService>()
                .ChangeAsync(
                    c.Actor,
                    update ? c.Id("groupId") : null,
                    c.Text("name"),
                    c.Body.GetProperty("permissions")
                        .EnumerateArray()
                        .Select(v => v.GetString()!)
                        .ToArray(),
                    update ? c.Stamp : null,
                    c.Ct
                )
        );
    }

    internal static void Map(RouteGroupBuilder api)
    {
        V2Call.Map(api, "createTeacher", async c =>
        {
            c.Status = 201;
            return await Account(
                c,
                await c.Get<EStudy.Application.Identity.V2.V2IdentityService>()
                    .InviteAsync(
                        c.Get<AccountService>(),
                        c.Actor,
                        c.Text("email"),
                        c.Text("handle"),
                        c.Text("displayName"),
                        c.Text("education"),
                        c.Text("bio"),
                        c.Ct
                    )
            );
        });
        V2Call.Map(api, "getPermissions", async c => new
        {
            groups = (await Q(c).GroupsAsync(c.Ct)).Select(Group),
            assignablePermissions = await Q(c).CodesAsync(c.Ct),
        });
        V2Call.Map(api, "createPermissionGroup", c => Save(c, false));
        V2Call.Map(api, "updatePermissionGroup", c => Save(c, true));
        V2Call.Map(api, "setAdminGroups", async c =>
            await Account(
                c,
                await c.Get<GroupService>()
                    .AssignAsync(
                        c.Actor,
                        Guid.Parse(c.Route("userId")),
                        c.Body.GetProperty("groupIds")
                            .EnumerateArray()
                            .Select(x => Parse(x.GetString()!))
                            .ToArray(),
                        c.Stamp,
                        c.Ct
                    )
            )
        );
        V2Call.Map(api, "listAccounts", async c =>
        {
            var q = c.Query("q")?.Trim().TrimStart('@') ?? "";
            var rows = (await Q(c).AccountsAsync(c.Ct)).Where(x =>
                (c.Query("role") == null || x.AccountKind == c.Query("role"))
                && (c.Query("state") == null || x.State == c.Query("state"))
                && (
                    x.Handle.Contains(q, StringComparison.OrdinalIgnoreCase)
                    || x.DisplayName.Contains(
                        q,
                        StringComparison.OrdinalIgnoreCase
                    )
                    || x.PublicCode == q
                )
            );
            var (accounts, nextCursor) = c.Slice(rows);
            var items = new List<object>();
            foreach (var x in accounts)
                items.Add(await Account(c, x));
            return new { items, nextCursor };
        });
        V2Call.Map(api, "changeAccountState", async c =>
            await Account(
                c,
                await c.Get<AccountService>()
                    .ChangeStateAsync(
                        c.Actor,
                        Guid.Parse(c.Route("userId")),
                        c.Text("state"),
                        c.Text("reason"),
                        c.Stamp,
                        c.Ct
                    )
            )
        );
        V2Call.Map(api, "listAuditEntries", async c =>
        {
            var from = c.Query("from") is { } start
                ? Date(start)
                : DateOnly.MinValue;
            var to = c.Query("to") is { } end ? Date(end) : DateOnly.MaxValue;
            return c.Page(
                (await Q(c).AuditAsync(c.Ct))
                    .Where(x =>
                        (
                            c.Query("actorId") == null
                            || Guid.Parse(c.Query("actorId")!) == x.ActorId
                        )
                        && (
                            c.Query("action") == null
                            || c.Query("action") == x.ActionCode
                        )
                        && DateOnly.FromDateTime(x.OccurredAt.AddHours(7))
                            >= from
                        && DateOnly.FromDateTime(x.OccurredAt.AddHours(7)) < to
                    )
                    .Select(x => new
                    {
                        eventId = Str(x.Id),
                        x.ActorId,
                        action = x.ActionCode,
                        x.TargetType,
                        targetId = x.TargetKey,
                        x.Reason,
                        occurredAt = Utc(x.OccurredAt),
                    })
            );
        });
        V2Call.Map(api, "getAdminDashboard", async c =>
        {
            var today = c.Command.Today;
            var from = c.Query("from") is { } start
                ? Date(start)
                : new DateOnly(today.Year, today.Month, 1);
            var to = c.Query("to") is { } end ? Date(end) : today.AddDays(1);
            if (from >= to)
                throw Invalid();
            var rights = c.Command.User.Permissions;
            var metrics = rights.Contains("analytics.read")
                ? await Q(c).MetricsAsync(from, to, c.Ct)
                : null;
            return new
            {
                pendingTeacherApplications = rights.Contains("teacher.manage")
                    ? (int?)
                        (await Q(c).TeachersAsync(c.Ct)).Count(x =>
                            x.State == "Pending"
                        )
                    : null,
                pendingClassReviews = rights.Contains("class.approve")
                    ? (int?)
                        (
                            await c.Get<ClassroomDirectory>()
                                .PendingAsync(c.Actor, c.Ct)
                        ).Count
                    : null,
                learning = metrics == null
                    ? null
                    : new
                    {
                        from,
                        to,
                        metrics.ActiveLearners,
                        metrics.CompletedSelfStudyLessons,
                        metrics.CompletedClassLessons,
                        metrics.CheckIns,
                    },
            };
        });
        V2Call.Map(api, "getTeacherApplication", async c => new
        {
            application = await Application(
                c,
                await c.Get<IProfileStore>().TeacherAsync(c.Actor, c.Ct)
            ),
        });
        V2Call.Map(api, "submitTeacherApplication", async c =>
        {
            var stamp = c.Optional("expectedStamp") == null ? null : c.Stamp;
            var t = await c.Get<AccountService>()
                .ApplyAsync(
                    c.Actor,
                    c.Text("education"),
                    c.Text("bio"),
                    stamp,
                    c.Ct
                );
            await Q(c)
                .BindAsync(
                    c.Actor,
                    c.Body.GetProperty("credentialAssetIds")
                        .EnumerateArray()
                        .Select(x => Parse(x.GetString()!))
                        .ToArray(),
                    c.Ct
                );
            if (stamp == null)
                c.Status = 201;
            return await Application(c, t);
        });
        V2Call.Map(api, "listTeacherApplications", async c =>
        {
            var (rows, nextCursor) = c.Slice(
                (await Q(c).TeachersAsync(c.Ct)).Where(x =>
                    c.Query("state") == null || x.State == c.Query("state")
                )
            );
            var items = new List<object?>();
            foreach (var t in rows)
                items.Add(await Application(c, t));
            return new { items, nextCursor };
        });
        V2Call.Map(api, "decideTeacher", async c =>
        {
            var id = Guid.Parse(c.Route("userId"));
            var decision = c.Text("decision") switch
            {
                "Approve" or "Reinstate" => "Active",
                "Reject" => "Rejected",
                "Suspend" => "Suspended",
                _ => throw Invalid(),
            };
            await c.Get<AccountService>()
                .DecideAsync(
                    c.Actor,
                    id,
                    decision,
                    c.Optional("reason"),
                    c.Stamp,
                    c.Ct
                );
            return await Application(
                c,
                await c.Get<IProfileStore>().TeacherAsync(id, c.Ct)
            );
        });
    }
}
