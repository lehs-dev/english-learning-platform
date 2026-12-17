using EStudy.Application.Catalog;
using EStudy.Application.Classroom;
using EStudy.Application.Identity.Profiles;
using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Classroom;
using EStudy.Domain.Learning.Attempts;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class AccessChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        ClassroomFixture room,
        CancellationToken ct
    )
    {
        var admin = users.Admin;
        var teacher = users.Teacher;
        var friend = users.Friend;
        var password = users.Password;
        var db = app.GetRequiredService<PlatformDbContext>();

        var accounts = app.GetRequiredService<AccountService>();
        var lessons = app.GetRequiredService<LessonService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var directory = app.GetRequiredService<ClassroomDirectory>();

        var oldTicket = await accounts.SignInAsync(
            "friend@example.test",
            password,
            ct
        );
        var friendProfile = await accounts.ResolveAsync(oldTicket, ct);
        var locked = await accounts.ChangeStateAsync(
            admin,
            friend,
            "Suspended",
            "Disabled",
            friendProfile.Stamp,
            ct
        );
        await Denied(
            () => attempts.ReadAsync(friend, room.AttemptId, ct),
            "platform.forbidden"
        );
        Check(
            (await directory.RosterAsync(teacher, room.ClassId, ct)).Count == 0,
            "suspended accounts excluded from active roster"
        );
        await accounts.ChangeStateAsync(
            admin,
            friend,
            "Active",
            "Restored",
            locked.Stamp,
            ct
        );
        await Denied(
            () => accounts.ResolveAsync(oldTicket, ct),
            "account.invalid_login"
        );
        var newDraft = await lessons.DraftAsync(
            teacher,
            room.LessonId,
            room.Draft with
            {
                Title = "Third",
            },
            ct
        );
        await lessons.PublishAsync(
            teacher,
            room.LessonId,
            newDraft.Id,
            newDraft.Stamp,
            ct
        );
        var previousVersion = await lessons.PreviewAsync(
            admin,
            room.LessonId,
            room.SecondVersionId,
            ct
        );
        await lessons.BlockAsync(
            admin,
            room.LessonId,
            room.SecondVersionId,
            previousVersion.Version.Stamp,
            "Replaced",
            ct
        );
        await Denied(
            () =>
                attempts.ApplyAsync(
                    friend,
                    new(room.AttemptId, "blocked", "Complete", []),
                    ct
                ),
            "content.not_found"
        );
        var reopened = await attempts.StartAsync(
            friend,
            new(room.LessonId, Guid.NewGuid()),
            ct
        );
        Check(
            reopened.VersionId == newDraft.Id
                && reopened.AttemptId != room.AttemptId
                && await db.Set<LearningAttempt>()
                    .AnyAsync(a =>
                        a.Id == room.AttemptId
                        && a.State == "Abandoned"
                        && a.EndReason == "Blocked"
                        && a.EndedAt != null
                    ),
            "blocked version abandoned before starting replacement"
        );
        await SectionChecks.RunAsync(
            app,
            users,
            room with
            {
                AttemptId = reopened.AttemptId,
            },
            ct
        );
        var secondTeacher = await accounts.ApplyAsync(
            friend,
            "Teaching",
            null,
            null,
            ct
        );
        await accounts.DecideAsync(
            admin,
            friend,
            "Active",
            null,
            secondTeacher.Stamp,
            ct
        );
        await Denied(
            () => lessons.DraftAsync(friend, room.LessonId, room.Draft, ct),
            "platform.forbidden"
        );
        await Denied(
            () => attempts.ReadAsync(friend, reopened.AttemptId, ct),
            "platform.forbidden"
        );
        Check(
            (await directory.RosterAsync(teacher, room.ClassId, ct)).Count == 0
                && await db.Set<ClassEnrollment>()
                    .AnyAsync(e =>
                        e.LearnerId == friend && e.State == "Active"
                    ),
            "promotion preserves historical enrollment without learner access"
        );
    }
}
