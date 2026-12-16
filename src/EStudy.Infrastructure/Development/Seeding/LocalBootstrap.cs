using System.Security.Claims;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.Development.Seeding;

// Explicit, local-only command. Existing registered accounts only; never run on a shared DB.
public static class LocalBootstrap
{
    public static async Task RunAsync(
        IServiceProvider services,
        string creatorEmail,
        string adminEmail,
        string? emergencyAdminEmail,
        string? teacherReviewAdminEmail = null
    )
    {
        if (
            string.Equals(
                creatorEmail,
                adminEmail,
                StringComparison.OrdinalIgnoreCase
            )
        )
            throw new InvalidOperationException("Use two different accounts.");
        if (
            emergencyAdminEmail is not null
            && (
                string.Equals(
                    emergencyAdminEmail,
                    creatorEmail,
                    StringComparison.OrdinalIgnoreCase
                )
                || string.Equals(
                    emergencyAdminEmail,
                    adminEmail,
                    StringComparison.OrdinalIgnoreCase
                )
            )
        )
            throw new InvalidOperationException(
                "Use a distinct account for local emergency takedown."
            );
        if (
            teacherReviewAdminEmail is not null
            && new[] { creatorEmail, adminEmail, emergencyAdminEmail }.Any(
                email =>
                    string.Equals(
                        email,
                        teacherReviewAdminEmail,
                        StringComparison.OrdinalIgnoreCase
                    )
            )
        )
            throw new InvalidOperationException(
                "Use a distinct account for local Teacher application review."
            );
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<StudyDbContext>();
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            CancellationToken.None
        );
        if (
            await GovernanceBootstrapState.IsInitializedAsync(
                db,
                CancellationToken.None
            )
        )
            throw new InvalidOperationException(
                "Legacy seed is disabled after controlled governance provisioning."
            );
        var users = scope.ServiceProvider.GetRequiredService<
            UserManager<IdentityUser<Guid>>
        >();
        var roles = scope.ServiceProvider.GetRequiredService<
            RoleManager<IdentityRole<Guid>>
        >();
        var creator = await users.FindByEmailAsync(creatorEmail)
            ?? throw new InvalidOperationException(
                "Register the creator account first."
            );
        var admin = await users.FindByEmailAsync(adminEmail)
            ?? throw new InvalidOperationException(
                "Register the admin account first."
            );
        var emergencyAdmin = emergencyAdminEmail is null
            ? null
            : await users.FindByEmailAsync(emergencyAdminEmail)
                ?? throw new InvalidOperationException(
                    "Register the emergency admin account first."
                );
        var teacherReviewer = teacherReviewAdminEmail is null
            ? null
            : await users.FindByEmailAsync(teacherReviewAdminEmail)
                ?? throw new InvalidOperationException(
                    "Register the local Teacher application reviewer first."
                );
        var affected = new HashSet<Guid>();
        await EnsureRole("Creator", [Permissions.Create]);
        await EnsureRole(
            "ContentAdmin",
            [
                Permissions.AdminAccess,
                Permissions.Review,
                Permissions.Approve,
                Permissions.Publish,
            ]
        );
        await EnsureMembership(creator, "Creator");
        await EnsureMembership(admin, "ContentAdmin");
        if (emergencyAdmin is not null)
        {
            await EnsureRole(
                "EmergencyContentAdmin",
                [Permissions.AdminAccess, Permissions.Unpublish]
            );
            await EnsureMembership(emergencyAdmin, "EmergencyContentAdmin");
        }
        if (teacherReviewer is not null)
        {
            await EnsureRole(
                "TeacherApplicationReviewer",
                [Permissions.AdminAccess, Permissions.TeacherApplicationReview]
            );
            await EnsureMembership(
                teacherReviewer,
                "TeacherApplicationReviewer"
            );
        }
        await AuthorizationEpochs.AdvanceAsync(
            db,
            affected,
            CancellationToken.None
        );
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        async Task EnsureMembership(IdentityUser<Guid> user, string name)
        {
            if (await users.IsInRoleAsync(user, name))
                return;
            Check(await users.AddToRoleAsync(user, name));
            affected.Add(user.Id);
        }
        async Task EnsureRole(string name, string[] codes)
        {
            var role = await roles.FindByNameAsync(name);
            if (role is null)
            {
                role = new IdentityRole<Guid>(name) { Id = Guid.NewGuid() };
                Check(await roles.CreateAsync(role));
            }
            if (
                await db.Set<RoleGovernanceState>()
                    .AnyAsync(s => s.RoleId == role.Id && s.ArchivedAt != null)
                || await db.Set<GovernedRoleGrant>()
                    .AnyAsync(g => g.RoleId == role.Id)
            )
                throw new InvalidOperationException(
                    "Local bootstrap cannot modify an archived or governed role."
                );
            var claims = await roles.GetClaimsAsync(role);
            var missing = codes
                .Where(code =>
                    !claims.Any(c => c.Type == "permission" && c.Value == code)
                )
                .ToArray();
            if (missing.Length == 0)
                return;
            foreach (
                var id in await db
                    .UserRoles.AsNoTracking()
                    .Where(m => m.RoleId == role.Id)
                    .Select(m => m.UserId)
                    .ToListAsync()
            )
                affected.Add(id);
            foreach (var code in missing)
                Check(
                    await roles.AddClaimAsync(
                        role,
                        new Claim("permission", code)
                    )
                );
        }
        static void Check(IdentityResult result)
        {
            if (!result.Succeeded)
                throw new InvalidOperationException(
                    "Local role setup failed: "
                        + string.Join(", ", result.Errors.Select(e => e.Code))
                );
        }
    }
}
