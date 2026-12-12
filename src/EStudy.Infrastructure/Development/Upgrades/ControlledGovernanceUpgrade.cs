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

// One explicit, bounded upgrade. No new membership, scope, stamp reset,
// bootstrap fallback or revival of previously removed capabilities.
public static class ControlledGovernanceUpgrade
{
    private const string Version = "tg01/v1";
    private const string Action = "identity.bootstrap.upgrade.tg01.v1";

    public static async Task RunAsync(
        IServiceProvider services,
        string database,
        string version,
        string reason,
        CancellationToken ct = default
    )
    {
        if (
            version
            is ControlledCourseAssignmentUpgrade.Version
                or ControlledCourseAssignmentUpgrade.AnalyticsVersion
                or ControlledCourseAssignmentUpgrade.AdminAnalyticsVersion
                or ControlledCourseAssignmentUpgrade.ScoringVersion
        )
        {
            await ControlledCourseAssignmentUpgrade.RunAsync(
                services,
                database,
                version,
                reason,
                ct
            );
            return;
        }
        if (version == ControlledReportScopeUpgrade.Version)
        {
            await ControlledReportScopeUpgrade.RunAsync(
                services,
                database,
                reason,
                ct
            );
            return;
        }
        if (
            version
            is TeacherGuidanceUpgrade.Version
                or TeacherGuidanceUpgrade.ProgressVersion
                or TeacherGuidanceUpgrade.AssignmentVersion
        )
        {
            await TeacherGuidanceUpgrade.UpgradeAsync(
                services,
                database,
                version,
                reason,
                ct
            );
            return;
        }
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
            || version != Version
            || reason.Length is < 1 or > 500
        )
            throw new InvalidOperationException(
                "Explicit local Development database, supported version and reason required."
            );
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
            ?? throw new InvalidOperationException(
                "Controlled initial provisioning is required."
            );
        if (await audits.AnyAsync(a => a.Action == Action, ct))
        {
            await tx.CommitAsync(ct);
            return;
        }
        using var details = JsonDocument.Parse(initial.SafeDetails!);
        var initialRoleId = details.RootElement.GetProperty("roleId").GetGuid();
        var target = initial.TargetId
            ?? throw new InvalidOperationException(
                "Missing initial target provenance."
            );
        var original = details
            .RootElement.GetProperty("permissions")
            .EnumerateArray()
            .Select(p => p.GetString()!)
            .ToHashSet(StringComparer.Ordinal);
        if (!AccountAuthorizationPolicy.HasSuperAdminCapabilities(original))
            throw Invalid();
        var normalizer = sp.GetRequiredService<ILookupNormalizer>();
        var adminRole = await db.Roles.SingleOrDefaultAsync(
            x => x.Id == initialRoleId,
            ct
        ) ?? throw Invalid();
        if (
            adminRole.NormalizedName
                != normalizer.NormalizeName("ControlledInitialAdministrator")
            || !await db.Set<RoleGovernanceState>()
                .AnyAsync(
                    x => x.RoleId == adminRole.Id && x.ArchivedAt == null,
                    ct
                )
            || !await db.UserRoles.AnyAsync(
                x => x.RoleId == adminRole.Id && x.UserId == target,
                ct
            )
            || await db.UserRoles.AnyAsync(
                x => x.RoleId == adminRole.Id && x.UserId != target,
                ct
            )
        )
            throw Invalid();
        var adminClaims = await db
            .RoleClaims.Where(x => x.RoleId == adminRole.Id)
            .ToArrayAsync(ct);
        var adminGrants = await db.Set<GovernedRoleGrant>()
            .Where(x => x.RoleId == adminRole.Id)
            .ToArrayAsync(ct);
        if (
            adminClaims.Any(c =>
                c.ClaimType != "permission"
                || !Permissions.IsRuntimeSupported(c.ClaimValue)
            )
            || adminGrants.Any(g => g.GrantedBy != target)
            || !original.SetEquals(
                adminClaims
                    .Select(c => c.ClaimValue!)
                    .Concat(adminGrants.Select(g => g.PermissionCode))
            )
        )
            throw Invalid();
        var eligible = await db.AccountStates.AnyAsync(
            s =>
                s.UserId == target
                && s.AccountKind == "Learner"
                && s.ActivationState == "Active"
                && s.ActivatedAt != null
                && !s.IsSuspended,
            ct
        );
        if (
            !eligible
            || !await db.Users.AnyAsync(
                u =>
                    u.Id == target
                    && u.EmailConfirmed
                    && u.PasswordHash != null
                    && u.SecurityStamp != null,
                ct
            )
        )
            throw Invalid();
        var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();
        var affected = new HashSet<Guid>();
        var changed = new List<object>();
        if (!original.Contains(Permissions.TeacherProfileReview))
        {
            db.Set<GovernedRoleGrant>()
                .Add(
                    new(
                        adminRole.Id,
                        Permissions.TeacherProfileReview,
                        target,
                        now
                    )
                );
            adminRole.ConcurrencyStamp = Guid.NewGuid().ToString("D");
            affected.Add(target);
            changed.Add(
                new
                {
                    roleId = adminRole.Id,
                    permission = Permissions.TeacherProfileReview,
                }
            );
        }

        var teacherRole = await db.Roles.SingleOrDefaultAsync(
            x =>
                x.NormalizedName
                == normalizer.NormalizeName(PortalRoles.PartnerTeacher),
            ct
        );
        if (teacherRole is not null)
        {
            var claims = await db
                .RoleClaims.Where(x => x.RoleId == teacherRole.Id)
                .ToArrayAsync(ct);
            var grants = await db.Set<GovernedRoleGrant>()
                .Where(x => x.RoleId == teacherRole.Id)
                .ToArrayAsync(ct);
            if (
                claims.Length != 1
                || claims[0].ClaimType != "permission"
                || claims[0].ClaimValue != Permissions.Create
                || grants.Any(g =>
                    g.PermissionCode != Permissions.ManageOwnTeacherProfile
                )
                || !await db.Set<RoleGovernanceState>()
                    .AnyAsync(
                        x => x.RoleId == teacherRole.Id && x.ArchivedAt == null,
                        ct
                    )
                || !await db.UserRoles.AnyAsync(
                    m => m.RoleId == teacherRole.Id,
                    ct
                )
                || await db.UserRoles.AnyAsync(
                    m =>
                        m.RoleId == teacherRole.Id
                        && (
                            !db.AccountStates.Any(s =>
                                s.UserId == m.UserId
                                && s.AccountKind == "Teacher"
                            )
                            || !db.Set<TeacherDecisionReceipt>()
                                .Any(r => r.TeacherId == m.UserId)
                            || !db.Set<EStudy.Domain.Identity.TeacherAccountLink>()
                                .Any(l => l.TeacherId == m.UserId)
                        ),
                    ct
                )
            )
                throw Invalid();
            if (grants.Length == 0)
            {
                db.Set<GovernedRoleGrant>()
                    .Add(
                        new(
                            teacherRole.Id,
                            Permissions.ManageOwnTeacherProfile,
                            target,
                            now
                        )
                    );
                teacherRole.ConcurrencyStamp = Guid.NewGuid().ToString("D");
                foreach (
                    var id in await db
                        .UserRoles.Where(m => m.RoleId == teacherRole.Id)
                        .Select(m => m.UserId)
                        .ToListAsync(ct)
                )
                    affected.Add(id);
                changed.Add(
                    new
                    {
                        roleId = teacherRole.Id,
                        permission = Permissions.ManageOwnTeacherProfile,
                    }
                );
            }
        }
        await AuthorizationEpochs.AdvanceAsync(db, affected, ct);
        audits.Add(
            new(
                null,
                Action,
                "Role",
                initialRoleId,
                now,
                Guid.NewGuid(),
                new
                {
                    version,
                    database,
                    reason,
                    changes = changed,
                    affectedAccounts = affected.Count,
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
            "Managed role provenance or current state does not match the supported upgrade. No grants changed."
        );
}
