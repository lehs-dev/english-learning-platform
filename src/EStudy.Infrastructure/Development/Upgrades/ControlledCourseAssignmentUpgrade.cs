using System.Text.Json;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Development.Upgrades;

internal static class ControlledCourseAssignmentUpgrade
{
    internal const string Version = "course-assignment/v1";
    internal const string AnalyticsVersion = "uc25/v1";
    internal const string AdminAnalyticsVersion = "uc30-analytics/v1";
    internal const string ScoringVersion = "p01-scoring/v1";
    internal const string ScoringAction =
        "identity.bootstrap.upgrade.p01.scoring.v1";
    internal const string AdminAnalyticsAction =
        "identity.bootstrap.upgrade.uc30.analytics.v1";
    private const string AssignmentAction =
        "identity.bootstrap.upgrade.course-assignment.v1";
    internal const string AnalyticsAction =
        "identity.bootstrap.upgrade.uc25.v1";

    internal static async Task RunAsync(
        IServiceProvider services,
        string database,
        string version,
        string reason,
        CancellationToken ct
    )
    {
        var (action, permission) = version switch
        {
            Version => (AssignmentAction, Permissions.AssignTeachers),
            AnalyticsVersion => (
                AnalyticsAction,
                Permissions.ReadTeacherAnalytics
            ),
            AdminAnalyticsVersion => (
                AdminAnalyticsAction,
                Permissions.ReadAnalytics
            ),
            ScoringVersion => (ScoringAction, Permissions.ConfigureScoring),
            _ => throw Invalid(),
        };
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<StudyDbContext>();
        var connection = new SqlConnectionStringBuilder(
            db.Database.GetConnectionString()
        );
        reason = reason?.Trim() ?? "";
        if (
            !sp.GetRequiredService<IHostEnvironment>().IsDevelopment()
            || connection.DataSource.Split(',')[0]
                is not ("localhost" or "127.0.0.1")
            || !connection.InitialCatalog.StartsWith(
                "EStudy",
                StringComparison.Ordinal
            )
            || database != connection.InitialCatalog
            || reason.Length is < 1 or > 500
        )
            throw Invalid();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var audits = db.Set<GovernanceAuditLog>();
        var initial = await audits
            .AsNoTracking()
            .SingleOrDefaultAsync(
                a => a.Action == ControlledGovernanceBootstrap.Action,
                ct
            )
            ?? throw Invalid();
        if (await audits.AnyAsync(a => a.Action == action, ct))
        {
            await tx.CommitAsync(ct);
            return;
        }
        using var details = JsonDocument.Parse(initial.SafeDetails!);
        var roleId = details.RootElement.GetProperty("roleId").GetGuid();
        var target = initial.TargetId ?? throw Invalid();
        var original = details
            .RootElement.GetProperty("permissions")
            .EnumerateArray()
            .Select(p => p.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        if (
            await audits.AnyAsync(
                a => a.Action == "identity.bootstrap.upgrade.tg01.v1",
                ct
            )
        )
            original.Add(Permissions.TeacherProfileReview);
        if (
            await audits.AnyAsync(
                a => a.Action == "identity.bootstrap.upgrade.reports.v1",
                ct
            )
        )
            original.UnionWith([
                Permissions.ReadReports,
                Permissions.AssignReports,
                Permissions.InvestigateReports,
                Permissions.ResolveReports,
                Permissions.DismissReports,
            ]);
        if (await audits.AnyAsync(a => a.Action == AssignmentAction, ct))
            original.Add(Permissions.AssignTeachers);
        if (await audits.AnyAsync(a => a.Action == AnalyticsAction, ct))
            original.Add(Permissions.ReadTeacherAnalytics);
        if (await audits.AnyAsync(a => a.Action == AdminAnalyticsAction, ct))
            original.Add(Permissions.ReadAnalytics);
        if (await audits.AnyAsync(a => a.Action == ScoringAction, ct))
            original.Add(Permissions.ConfigureScoring);
        var normalizer = sp.GetRequiredService<ILookupNormalizer>();
        var role = await db.Roles.SingleOrDefaultAsync(
            r =>
                r.Id == roleId
                && r.NormalizedName
                    == normalizer.NormalizeName(
                        "ControlledInitialAdministrator"
                    ),
            ct
        ) ?? throw Invalid();
        if (
            !await db.Set<RoleGovernanceState>()
                .AnyAsync(s => s.RoleId == roleId && s.ArchivedAt == null, ct)
            || !await db.UserRoles.AnyAsync(
                m => m.RoleId == roleId && m.UserId == target,
                ct
            )
            || await db.UserRoles.AnyAsync(
                m => m.RoleId == roleId && m.UserId != target,
                ct
            )
            || !await db.Set<AccountGovernanceState>()
                .AnyAsync(s => s.UserId == target && s.AllTeachers, ct)
        )
            throw Invalid();
        var claims = await db
            .RoleClaims.Where(c => c.RoleId == roleId)
            .ToArrayAsync(ct);
        var grants = await db.Set<GovernedRoleGrant>()
            .Where(g => g.RoleId == roleId)
            .ToArrayAsync(ct);
        var actor = await sp.GetRequiredService<IIdentityAccess>()
            .GetActorAsync(target, ct);
        if (
            actor is null
            || !AccountAuthorizationPolicy.HasSuperAdminCapabilities(
                actor.Permissions
            )
            || claims.Any(c =>
                c.ClaimType != "permission"
                || !Permissions.IsRuntimeSupported(c.ClaimValue)
            )
            || grants.Any(g => g.GrantedBy != target)
            || !original.SetEquals(
                claims
                    .Select(c => c.ClaimValue!)
                    .Concat(grants.Select(g => g.PermissionCode))
            )
            || original.Contains(permission)
        )
            throw Invalid();
        if (
            version == AdminAnalyticsVersion
            && !await db.Set<AccountGovernanceState>()
                .AnyAsync(s => s.UserId == target && s.AllLearners, ct)
        )
            throw Invalid();
        var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();
        db.Set<GovernedRoleGrant>().Add(new(roleId, permission, target, now));
        role.ConcurrencyStamp = Guid.NewGuid().ToString("D");
        await AuthorizationEpochs.AdvanceAsync(db, [target], ct);
        audits.Add(
            new(
                null,
                action,
                "Role",
                roleId,
                now,
                Guid.NewGuid(),
                new
                {
                    database,
                    reason,
                    permission,
                }
            )
        );
        await db.SaveChangesAsync(ct);
        await sp.GetRequiredService<AccountGovernanceAuthority>()
            .RequireLastEligibleAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static InvalidOperationException Invalid() =>
        new(
            "Explicit local Development and unchanged initial administrator provenance required. No grants changed."
        );
}
