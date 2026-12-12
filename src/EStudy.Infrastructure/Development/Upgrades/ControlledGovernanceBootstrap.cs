using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Development.Upgrades;

// Initial provisioning only. The authenticated OS operator must explicitly
// identify a pre-existing, verified account. Never a recovery or reset path.
public static class ControlledGovernanceBootstrap
{
    internal const string Action = "identity.bootstrap.initial";

    internal static Task<bool> IsInitializedAsync(
        StudyDbContext db,
        CancellationToken ct
    ) => db.Set<GovernanceAuditLog>().AnyAsync(x => x.Action == Action, ct);

    public static async Task RunAsync(
        IServiceProvider services,
        Guid targetId,
        string reason,
        CancellationToken ct = default
    )
    {
        using var scope = services.CreateScope();
        var sp = scope.ServiceProvider;
        if (!sp.GetRequiredService<IHostEnvironment>().IsDevelopment())
            throw new InvalidOperationException(
                "Initial provisioning requires Development."
            );
        var db = sp.GetRequiredService<StudyDbContext>();
        var connection = new SqlConnectionStringBuilder(
            db.Database.GetConnectionString()
        );
        if (
            connection.DataSource.Split(',')[0]
                is not ("localhost" or "127.0.0.1")
            || !connection.InitialCatalog.StartsWith(
                "EStudy",
                StringComparison.Ordinal
            )
        )
            throw new InvalidOperationException(
                "Initial provisioning requires an explicitly selected local EStudy database."
            );
        reason = reason?.Trim() ?? "";
        if (targetId == Guid.Empty || reason.Length is < 1 or > 500)
            throw new InvalidOperationException(
                "Explicit target account and reason (1–500 characters) required."
            );
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        if (await IsInitializedAsync(db, ct))
            throw new InvalidOperationException(
                "Initial provisioning already performed. This command cannot recover or add Super Admins."
            );
        // No recovery on an existing governed installation, even if all current
        // protected administrators have been suspended or lost credentials.
        if (
            await db.Set<GovernedRoleGrant>()
                .AnyAsync(
                    g =>
                        AccountAuthorizationPolicy.ProtectedCapabilities.Contains(
                            g.PermissionCode
                        ),
                    ct
                )
        )
            throw new InvalidOperationException(
                "Existing protected governance grants require operational recovery procedure."
            );
        var user = await db.Users.SingleOrDefaultAsync(
            x => x.Id == targetId,
            ct
        );
        var state = await db.AccountStates.SingleOrDefaultAsync(
            x => x.UserId == targetId,
            ct
        );
        if (
            user is null
            || state is null
            || state.IsSuspended
            || state.AccountKind != "Learner"
            || state.ActivationState != "Active"
            || state.ActivatedAt is null
            || !user.EmailConfirmed
            || string.IsNullOrWhiteSpace(user.PasswordHash)
            || string.IsNullOrWhiteSpace(user.SecurityStamp)
            || user.LockoutEnabled && user.LockoutEnd > DateTimeOffset.UtcNow
        )
            throw new InvalidOperationException(
                "Target must be an eligible confirmed active local account."
            );
        const string name = "ControlledInitialAdministrator";
        var normalizer = sp.GetRequiredService<ILookupNormalizer>();
        var normalized = normalizer.NormalizeName(name);
        if (await db.Roles.AnyAsync(x => x.NormalizedName == normalized, ct))
            throw new InvalidOperationException(
                "Reserved role name already exists; no grants changed."
            );
        var role = new IdentityRole<Guid>(name)
        {
            Id = Guid.NewGuid(),
            NormalizedName = normalized,
            ConcurrencyStamp = Guid.NewGuid().ToString("D"),
        };
        var now = sp.GetRequiredService<TimeProvider>().GetUtcNow();
        // Explicit, bounded initial bundle: protected governance plus existing
        // authoring/review actions, not all catalogue identifiers.
        var codes = AccountAuthorizationPolicy
            .ProtectedCapabilities.Concat(
                new[]
                {
                    Permissions.Create,
                    Permissions.Review,
                    Permissions.Approve,
                    Permissions.Publish,
                    Permissions.Unpublish,
                    Permissions.ReturnContent,
                    Permissions.TeacherApplicationReview,
                    Permissions.ReverseXp,
                    Permissions.ExcludeLeaderboard,
                    Permissions.ReinstateLeaderboard,
                    Permissions.TeacherApplicationApprove,
                    Permissions.TeacherActivationReissue,
                    Permissions.TeacherProfileReview,
                }
            )
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        db.Roles.Add(role);
        db.Set<RoleGovernanceState>().Add(new(role.Id));
        foreach (var code in codes)
            if (Permissions.IsRuntimeSupported(code))
                db.RoleClaims.Add(
                    new IdentityRoleClaim<Guid>
                    {
                        RoleId = role.Id,
                        ClaimType = "permission",
                        ClaimValue = code,
                    }
                );
            else
                db.Set<GovernedRoleGrant>()
                    .Add(new(role.Id, code, targetId, now));
        db.UserRoles.Add(
            new IdentityUserRole<Guid> { UserId = targetId, RoleId = role.Id }
        );
        var governance = await db.Set<AccountGovernanceState>()
            .SingleOrDefaultAsync(x => x.UserId == targetId, ct);
        if (governance is null)
        {
            governance = new(targetId);
            db.Set<AccountGovernanceState>().Add(governance);
        }
        governance.ChangeScopes(true, true);
        governance.Advance();
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.ConcurrencyStamp = Guid.NewGuid().ToString("D");
        // Null actor identifies controlled local operator, not an impersonated target.
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    null,
                    Action,
                    "Account",
                    targetId,
                    now,
                    Guid.NewGuid(),
                    new
                    {
                        reason,
                        source = "development-local-operator",
                        roleId = role.Id,
                        permissions = codes,
                        allLearners = true,
                        allTeachers = true,
                    }
                )
            );
        await db.SaveChangesAsync(ct);
        await sp.GetRequiredService<AccountGovernanceAuthority>()
            .RequireLastEligibleAsync(ct);
        await tx.CommitAsync(ct);
    }
}
