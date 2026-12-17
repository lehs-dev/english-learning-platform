using EStudy.Application.Engagement.Planning;
using EStudy.Application.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class AccountChecks
{
    internal static async Task<PlatformUsers> RunAsync(
        IServiceProvider app,
        CancellationToken ct
    )
    {
        var db = app.GetRequiredService<PlatformDbContext>();

        var accounts = app.GetRequiredService<AccountService>();
        var plans = app.GetRequiredService<PlanningService>();
        var password = Guid.NewGuid().ToString("N") + "1!Test";
        var admin = (
            await accounts.BootstrapAdminAsync(
                "admin@example.test",
                password,
                "admin",
                "Admin",
                ct
            )
        ).UserId;
        await Denied(
            () =>
                accounts.BootstrapAdminAsync(
                    "next@example.test",
                    password,
                    "next",
                    "Admin",
                    ct
                ),
            "admin.exists"
        );
        async Task<Guid> Register(string handle, bool ranked = true)
        {
            var registered = await accounts.RegisterAsync(
                handle + "@example.test",
                password,
                handle,
                handle,
                ct
            );
            var settings = await accounts.SetPreferencesAsync(
                registered.UserId,
                new(1, 3, 10, InRanking: ranked),
                null,
                ct
            );
            Check(
                registered.AccountKind == "Learner"
                    && registered.Stamp.Length == 8
                    && settings.Stamp.Length == 8,
                handle + " registered"
            );
            return registered.UserId;
        }
        var teacher = await Register("teacher");
        var learner = await Register("learner");
        var friend = await Register("friend", false);
        await Denied(
            () =>
                accounts.RegisterAsync(
                    "duplicate@example.test",
                    password,
                    "learner",
                    "Other",
                    ct
                ),
            "platform.duplicate"
        );
        Check(
            !await db.Users.AnyAsync(u => u.Email == "duplicate@example.test"),
            "failed profile rolls back Identity"
        );
        var ticket = await accounts.SignInAsync(
            "teacher@example.test",
            password,
            ct
        );
        var application = await accounts.ApplyAsync(
            teacher,
            "English",
            null,
            null,
            ct
        );
        await Denied(
            () =>
                accounts.DecideAsync(
                    teacher,
                    teacher,
                    "Active",
                    null,
                    application.Stamp,
                    ct
                ),
            "platform.forbidden"
        );
        await accounts.DecideAsync(
            admin,
            teacher,
            "Rejected",
            "Add details",
            application.Stamp,
            ct
        );
        var rejected = await accounts.ApplicationAsync(teacher, teacher, ct);
        var pending = await accounts.ApplyAsync(
            teacher,
            "BA English",
            null,
            rejected.Stamp,
            ct
        );
        await Denied(
            () =>
                accounts.DecideAsync(
                    admin,
                    teacher,
                    "Active",
                    null,
                    rejected.Stamp,
                    ct
                ),
            "platform.stale"
        );
        Check(
            (await accounts.ResolveAsync(ticket, ct)).AccountKind == "Learner",
            "pending retains learner access"
        );
        Check(
            (await accounts.PendingAsync(admin, ct)).Single().UserId == teacher,
            "admin application queue"
        );
        // Fail inside the nested trigger after the account and Identity membership have changed.
        await db.Database.ExecuteSqlRawAsync(
            """
            CREATE TRIGGER app.FailTeacherAudit ON app.AuditEvents AFTER INSERT AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE ActionCode='teacher.decision')
                    THROW 51033, 'Injected decision audit failure', 1;
            END
            """
        );
        await Denied(
            () =>
                accounts.DecideAsync(
                    admin,
                    teacher,
                    "Active",
                    null,
                    pending.Stamp,
                    ct
                ),
            "teacher.invalid_decision"
        );
        await db.Database.ExecuteSqlRawAsync(
            "DROP TRIGGER app.FailTeacherAudit"
        );
        Check(
            (await accounts.ResolveAsync(ticket, ct)).AccountKind == "Learner"
                && (await accounts.ApplicationAsync(admin, teacher, ct)).State
                    == "Pending"
                && (
                    await accounts.AuditAsync(
                        admin,
                        "Teacher",
                        teacher.ToString(),
                        ct
                    )
                ).Count == 1,
            "failed decision preserves old permissions, ticket, application and audit"
        );
        var promoted = await accounts.DecideAsync(
            admin,
            teacher,
            "Active",
            null,
            pending.Stamp,
            ct
        );
        Check(
            promoted.AccountKind == "Teacher"
                && promoted.UserId == ticket.UserId
                && await db.UserRoles.CountAsync(r => r.UserId == teacher) == 1,
            "same user, exactly one new role"
        );
        await Denied(
            () => accounts.ResolveAsync(ticket, ct),
            "account.invalid_login"
        );
        await Denied(
            () => plans.TodayAsync(teacher, true, ct),
            "platform.forbidden"
        );
        var fresh = await accounts.SignInAsync(
            "teacher@example.test",
            password,
            ct
        );
        Check(
            (await accounts.ResolveAsync(fresh, ct)).AccountKind == "Teacher"
                && (
                    await accounts.AuditAsync(
                        admin,
                        "Teacher",
                        teacher.ToString(),
                        ct
                    )
                ).Count == 2,
            "new workspace and decision history"
        );

        return new(admin, teacher, learner, friend, password);
    }
}
