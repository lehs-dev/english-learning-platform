using System.Text.Json;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Development.Upgrades;

// Explicit Development-only activation and course scope. Never grants a role
// membership, Super Admin, arbitrary capability, password or global report scope.
internal static class ControlledReportScopeUpgrade
{
    internal const string Version = "reports/v1";
    private const string Activation = "identity.bootstrap.upgrade.reports.v1";
    private static readonly string[] Codes =
    [
        Permissions.ReadReports,
        Permissions.AssignReports,
        Permissions.InvestigateReports,
        Permissions.ResolveReports,
        Permissions.DismissReports,
    ];

    internal static async Task RunAsync(
        IServiceProvider services,
        string database,
        string reason,
        CancellationToken ct
    )
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<StudyDbContext>();
        var config = sp.GetRequiredService<IConfiguration>();
        var connection = new SqlConnectionStringBuilder(
            db.Database.GetConnectionString()
        );
        var operation = config["GovernanceUpgrade:ReportScopeOperation"];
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
            || operation is not ("grant" or "revoke")
            || !Guid.TryParse(
                config["GovernanceUpgrade:ReportCourseVersionId"],
                out var versionId
            )
            || versionId == Guid.Empty
            || !Guid.TryParse(
                config["GovernanceUpgrade:ReportModeratorId"],
                out var moderatorId
            )
            || moderatorId == Guid.Empty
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
        var initialId = initial.TargetId ?? throw Invalid();
        using var details = JsonDocument.Parse(initial.SafeDetails!);
        var roleId = details.RootElement.GetProperty("roleId").GetGuid();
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
                a =>
                    a.Action
                    == "identity.bootstrap.upgrade.course-assignment.v1",
                ct
            )
        )
            original.Add(Permissions.AssignTeachers);
        if (
            await audits.AnyAsync(
                a =>
                    a.Action
                    == ControlledCourseAssignmentUpgrade.AnalyticsAction,
                ct
            )
        )
            original.Add(Permissions.ReadTeacherAnalytics);
        if (
            await audits.AnyAsync(
                a =>
                    a.Action
                    == ControlledCourseAssignmentUpgrade.AdminAnalyticsAction,
                ct
            )
        )
            original.Add(Permissions.ReadAnalytics);
        if (
            await audits.AnyAsync(
                a =>
                    a.Action == ControlledCourseAssignmentUpgrade.ScoringAction,
                ct
            )
        )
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
                m => m.RoleId == roleId && m.UserId == initialId,
                ct
            )
            || await db.UserRoles.AnyAsync(
                m => m.RoleId == roleId && m.UserId != initialId,
                ct
            )
        )
            throw Invalid();
        var initialActor = await sp.GetRequiredService<IIdentityAccess>()
            .GetActorAsync(initialId, ct);
        if (
            initialActor is null
            || !AccountAuthorizationPolicy.HasSuperAdminCapabilities(
                initialActor.Permissions
            )
        )
            throw Invalid();
        var courseId = await db
            .CourseVersions.Where(v => v.Id == versionId)
            .Select(v => (Guid?)v.CourseId)
            .SingleOrDefaultAsync(ct)
            ?? throw Invalid();
        var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();
        var affected = new HashSet<Guid>();
        var activated = await audits.AnyAsync(a => a.Action == Activation, ct);
        if (!activated)
        {
            if (operation != "grant")
                throw Invalid();
            var claims = await db
                .RoleClaims.Where(c => c.RoleId == roleId)
                .ToArrayAsync(ct);
            var grants = await db.Set<GovernedRoleGrant>()
                .Where(g => g.RoleId == roleId)
                .ToArrayAsync(ct);
            if (
                claims.Any(c =>
                    c.ClaimType != "permission"
                    || !Permissions.IsRuntimeSupported(c.ClaimValue)
                )
                || grants.Any(g => g.GrantedBy != initialId)
                || !original.SetEquals(
                    claims
                        .Select(c => c.ClaimValue!)
                        .Concat(grants.Select(g => g.PermissionCode))
                )
                || Codes.Any(original.Contains)
            )
                throw Invalid();
            foreach (var code in Codes)
                db.Set<GovernedRoleGrant>()
                    .Add(new(roleId, code, initialId, now));
            role.ConcurrencyStamp = Guid.NewGuid().ToString("D");
            affected.Add(initialId);
            audits.Add(
                new(
                    null,
                    Activation,
                    "Role",
                    roleId,
                    now,
                    Guid.NewGuid(),
                    new
                    {
                        database,
                        reason,
                        codes = Codes,
                    }
                )
            );
            await db.SaveChangesAsync(ct);
        }
        // The activation marker never repairs or restores a revoked grant.
        var current = await CurrentIdentityGrants.ReadGovernanceAsync(
            db,
            initialId,
            ct
        );
        if (!Codes.All(current.Contains))
            throw Invalid();
        var target = await sp.GetRequiredService<IIdentityAccess>()
            .GetActorAsync(moderatorId, ct);
        var scopeRows = db.Set<ReportModeratorScope>();
        var existing = await scopeRows.SingleOrDefaultAsync(
            s => s.ModeratorId == moderatorId && s.CourseId == courseId,
            ct
        );
        if (operation == "grant")
        {
            if (
                target is null
                || target.AccountKind == "Teacher"
                || !target.Has(Permissions.AdminAccess)
                || !target.Has(Permissions.ReadReports)
            )
                throw Invalid();
            if (existing is null)
            {
                scopeRows.Add(
                    new(moderatorId, courseId, versionId, initialId, now)
                );
                affected.Add(moderatorId);
                audits.Add(
                    new(
                        null,
                        "reports.scope.grant",
                        "Account",
                        moderatorId,
                        now,
                        Guid.NewGuid(),
                        new
                        {
                            courseId,
                            versionId,
                            reason,
                        }
                    )
                );
            }
        }
        else if (existing is not null)
        {
            scopeRows.Remove(existing);
            affected.Add(moderatorId);
            audits.Add(
                new(
                    null,
                    "reports.scope.revoke",
                    "Account",
                    moderatorId,
                    now,
                    Guid.NewGuid(),
                    new
                    {
                        courseId,
                        versionId,
                        reason,
                    }
                )
            );
        }
        await AuthorizationEpochs.AdvanceAsync(db, affected, ct);
        await db.SaveChangesAsync(ct);
        await sp.GetRequiredService<AccountGovernanceAuthority>()
            .RequireLastEligibleAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static InvalidOperationException Invalid() =>
        new(
            "Explicit local Development, controlled administrator provenance, course version and moderator scope operation required. No grants changed."
        );
}
