using EStudy.Application.Catalog;
using EStudy.Application.Classroom;
using EStudy.Application.Learning.Attempts;
using Microsoft.Extensions.DependencyInjection;
using static PlatformAssert;

internal static class SectionChecks
{
    internal static async Task RunAsync(
        IServiceProvider app,
        PlatformUsers users,
        ClassroomFixture room,
        CancellationToken ct
    )
    {
        var classes = app.GetRequiredService<ClassroomService>();
        var lessons = app.GetRequiredService<LessonService>();
        var attempts = app.GetRequiredService<AttemptService>();
        var member = users.Friend;
        var author = users.Teacher;
        var active = await attempts.ReadAsync(member, room.AttemptId, ct);
        var progress = await attempts.ApplyAsync(
            member,
            new(
                room.AttemptId,
                "read-first",
                "Progress",
                active.Attempt.Stamp,
                active.Blocks[0].BlockId
            ),
            ct
        );
        await attempts.ApplyAsync(
            member,
            new(room.AttemptId, "end-first", "Complete", progress.Stamp),
            ct
        );
        var section = await classes.AddSectionAsync(
            author,
            room.ClassId,
            "Unit two",
            2,
            ct
        );

        async Task<long> AddAsync(int position)
        {
            var lesson = await lessons.CreateAsync(
                author,
                "Class",
                room.ClassId,
                position,
                section.SectionKey,
                ct
            );
            var draft = await lessons.DraftAsync(
                author,
                lesson.Id,
                room.Draft,
                ct
            );
            await lessons.PublishAsync(
                author,
                lesson.Id,
                draft.Id,
                draft.Stamp,
                ct
            );
            return lesson.Id;
        }

        async Task<int> FinishAsync(long id)
        {
            var start = await attempts.StartAsync(
                member,
                new(id, Guid.NewGuid()),
                ct
            );
            var view = await attempts.ReadAsync(member, start.AttemptId, ct);
            var read = await attempts.ApplyAsync(
                member,
                new(
                    start.AttemptId,
                    Guid.NewGuid().ToString(),
                    "Progress",
                    start.Stamp,
                    view.Blocks[0].BlockId
                ),
                ct
            );
            var end = await attempts.ApplyAsync(
                member,
                new(
                    start.AttemptId,
                    Guid.NewGuid().ToString(),
                    "Complete",
                    read.Stamp
                ),
                ct
            );
            return end.XpAwarded;
        }

        var first = await AddAsync(2);
        var second = await AddAsync(3);
        await Denied(
            () => attempts.StartAsync(member, new(second, Guid.NewGuid()), ct),
            "content.not_found"
        );
        Check(
            await FinishAsync(first) == 20
                && await FinishAsync(second) == 70
                && await FinishAsync(second) == 0,
            "ordered lessons, only the last accessible lesson earns section XP once"
        );
    }
}
