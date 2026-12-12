using System.Text.Json;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Identity;

internal static class TeacherGuidanceGrants
{
    internal const string Version = "tg02/v1";
    internal const string ProgressVersion = "tg03/v1";
    internal const string AssignmentVersion = "tg05/v1";
    private static readonly string[] GuidanceTemplate =
    [
        Permissions.ManageOwnTeacherProfile,
        Permissions.ManageOwnTeacherOffering,
        Permissions.ManageOwnTeacherRelationships,
    ];
    private static readonly string[] ProgressTemplate =
    [
        .. GuidanceTemplate,
        Permissions.ReadScopedTeacherProgress,
    ];
    internal static readonly string[] Template =
    [
        .. ProgressTemplate,
        Permissions.ManageScopedTeacherAssignments,
    ];
    private const string GuidanceAction = "identity.bootstrap.upgrade.tg02.v1";
    private const string GuidanceCreated = "teachers.role.template.tg02.v1";
    private const string ProgressCreated = "teachers.role.template.tg03.v1";
    private const string ProgressAction = "identity.bootstrap.upgrade.tg03.v1";
    internal const string TemplateCreated = "teachers.role.template.tg05.v1";

    internal static async Task UpgradeAsync(
        IServiceProvider services,
        string database,
        string version,
        string reason,
        CancellationToken ct
    )
    {
        if (version is not (Version or ProgressVersion or AssignmentVersion))
            throw Invalid();
        var assignment = version == AssignmentVersion;
        var progress = version == ProgressVersion;
        var action =
            assignment ? "identity.bootstrap.upgrade.tg05.v1"
            : progress ? ProgressAction
            : GuidanceAction;
        var required =
            assignment ? Template
            : progress ? ProgressTemplate
            : GuidanceTemplate;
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
        var adminRoleId = details.RootElement.GetProperty("roleId").GetGuid();
        var target = initial.TargetId ?? throw Invalid();
        var normalizer = sp.GetRequiredService<ILookupNormalizer>();
        if (
            !await db.Roles.AnyAsync(
                r =>
                    r.Id == adminRoleId
                    && r.NormalizedName
                        == normalizer.NormalizeName(
                            "ControlledInitialAdministrator"
                        ),
                ct
            )
        )
            throw Invalid();
        if (
            !await db.UserRoles.AnyAsync(
                m => m.UserId == target && m.RoleId == adminRoleId,
                ct
            )
            || await db.UserRoles.AnyAsync(
                m => m.RoleId == adminRoleId && m.UserId != target,
                ct
            )
            || !await db.Set<RoleGovernanceState>()
                .AnyAsync(
                    s => s.RoleId == adminRoleId && s.ArchivedAt == null,
                    ct
                )
            || !await db.AccountStates.AnyAsync(
                s =>
                    s.UserId == target
                    && s.AccountKind == "Learner"
                    && s.ActivationState == "Active"
                    && !s.IsSuspended,
                ct
            )
            || !await db.Users.AnyAsync(
                u =>
                    u.Id == target
                    && u.EmailConfirmed
                    && u.PasswordHash != null,
                ct
            )
        )
            throw Invalid();
        var current = await CurrentIdentityGrants.ReadGovernanceAsync(
            db,
            target,
            ct
        );
        if (
            !GovernancePolicy.HasSuperAdminCapabilities(current)
            || !current.Contains(Permissions.TeacherProfileReview)
        )
            throw Invalid();
        var role = await db.Roles.SingleOrDefaultAsync(
            r =>
                r.NormalizedName
                == normalizer.NormalizeName(
                    TeacherPartnershipStore.TeacherRole
                ),
            ct
        );
        var changed = new List<string>();
        var affected = new List<Guid>();
        if (role is not null)
        {
            var legacy = await db
                .RoleClaims.Where(c => c.RoleId == role.Id)
                .ToArrayAsync(ct);
            var grants = await db.Set<GovernedRoleGrant>()
                .Where(g => g.RoleId == role.Id)
                .ToArrayAsync(ct);
            var codes = grants
                .Select(g => g.PermissionCode)
                .ToHashSet(StringComparer.Ordinal);
            if (
                legacy.Length != 1
                || legacy[0].ClaimType != "permission"
                || legacy[0].ClaimValue != Permissions.Create
                || !(
                    codes.SetEquals(Template)
                    || codes.SetEquals(ProgressTemplate)
                    || (!assignment && codes.SetEquals(GuidanceTemplate))
                    || (
                        !assignment
                        && !progress
                        && codes.SetEquals([
                            Permissions.ManageOwnTeacherProfile,
                        ])
                    )
                )
                || !await db.Set<RoleGovernanceState>()
                    .AnyAsync(
                        s => s.RoleId == role.Id && s.ArchivedAt == null,
                        ct
                    )
                || !await db.UserRoles.AnyAsync(m => m.RoleId == role.Id, ct)
                || await db.UserRoles.AnyAsync(
                    m =>
                        m.RoleId == role.Id
                        && (
                            !db.AccountStates.Any(s =>
                                s.UserId == m.UserId
                                && s.AccountKind == "Teacher"
                            )
                            || !db.Set<TeacherDecisionReceipt>()
                                .Any(r => r.TeacherId == m.UserId)
                            || !db.Set<TeacherAccountLink>()
                                .Any(l => l.TeacherId == m.UserId)
                        ),
                    ct
                )
            )
                throw Invalid();
            var missing = required
                .Where(code => !codes.Contains(code))
                .ToArray();
            // A newly created current template is never repaired after revocation.
            // TG03 only upgrades an exact, proven TG02 template.
            if (missing.Length > 0)
            {
                if (
                    await audits.AnyAsync(
                        a =>
                            a.Action == TemplateCreated
                            && a.TargetId == role.Id,
                        ct
                    )
                )
                    throw Invalid();
                var knownGuidance = await audits.AnyAsync(
                    a =>
                        (
                            a.Action == GuidanceCreated
                            || a.Action == GuidanceAction
                        )
                        && a.TargetId == role.Id,
                    ct
                );
                var knownProgress = await audits.AnyAsync(
                    a =>
                        (
                            a.Action == ProgressCreated
                            || a.Action == ProgressAction
                        )
                        && a.TargetId == role.Id,
                    ct
                );
                if (
                    assignment
                        ? !knownProgress || !codes.SetEquals(ProgressTemplate)
                    : progress ? !knownGuidance || knownProgress
                    : knownGuidance || knownProgress
                )
                    throw Invalid();
            }
            var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();
            foreach (var code in missing)
            {
                db.Set<GovernedRoleGrant>()
                    .Add(new(role.Id, code, target, now));
                changed.Add(code);
            }
            if (changed.Count > 0)
            {
                role.ConcurrencyStamp = Guid.NewGuid().ToString("D");
                affected = await db
                    .UserRoles.Where(m => m.RoleId == role.Id)
                    .Select(m => m.UserId)
                    .ToListAsync(ct);
                await AuthorizationEpochs.AdvanceAsync(db, affected, ct);
            }
        }
        audits.Add(
            new(
                null,
                action,
                "Role",
                role?.Id ?? adminRoleId,
                sp.GetRequiredService<TimeProvider>().GetUtcNow(),
                Guid.NewGuid(),
                new
                {
                    version,
                    database,
                    reason,
                    changed,
                    affectedAccounts = affected.Count,
                }
            )
        );
        await db.SaveChangesAsync(ct);
        await sp.GetRequiredService<GovernanceAuthority>()
            .RequireLastEligibleAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static InvalidOperationException Invalid() =>
        new(
            "Managed TG-01 template, eligible controlled installation and explicit local upgrade required."
        );
}
