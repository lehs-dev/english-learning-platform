using EStudy.Application.SelfStudy;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.SelfStudy;

internal static class StudyPlanProgressTests
{
    private static readonly DateOnly Today = new(2026, 12, 16);
    private static readonly DateTimeOffset Midnight = new(
        2026,
        12,
        15,
        17,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Study plan",
            ("Completion history distinguishes today from earlier study", () =>
                Sync(CompletionDays)
            ),
            (
                "The latest course completion takes priority over a reopened lesson",
                () => Sync(CourseCompletion)
            ),
            (
                "Every enrollment suggests one new lesson alongside its open sessions",
                () => Sync(Suggestions)
            )
        );

    private static void CompletionDays()
    {
        var progress = StudyPlanProgress.Calculate(
            Today,
            [],
            [
                new(
                    "before",
                    "Grammar",
                    Midnight.AddMinutes(-5),
                    Midnight.AddTicks(-1),
                    0
                ),
                new("after", "Reading", Midnight.AddMinutes(-1), Midnight, 0),
            ],
            [],
            []
        );
        Equal(2, progress.Done.Count);
        Equal("after", progress.TodayDone.Single());
    }

    private static void CourseCompletion()
    {
        var enrollment = Guid.NewGuid();
        var version = Guid.NewGuid();
        var completed = Guid.NewGuid();
        var past = Guid.NewGuid();
        var yesterday = Midnight.AddDays(-1);
        var progress = StudyPlanProgress.Calculate(
            Today,
            [],
            [],
            [
                new(enrollment, completed, yesterday, Midnight),
                new(enrollment, completed, yesterday.AddMinutes(-1), yesterday),
                new(enrollment, past, yesterday.AddMinutes(-1), yesterday),
            ],
            [
                new(
                    enrollment,
                    version,
                    completed,
                    "Today",
                    Guid.NewGuid(),
                    1,
                    1
                ),
                new(enrollment, version, past, "Yesterday", null, 0, 0),
            ]
        );
        var task = progress.CourseTasks.Single();
        Equal($"khoa-hoc/{version:D}/{completed:D}", task.Id);
        Equal(
            $"course-lesson:{enrollment:D}:{completed:D}",
            progress.TodayDone.Single()
        );
        Equal(task.CompletionKey, progress.TodayDone.Single());
        Equal(0, progress.Active.Count);
    }

    private static void Suggestions()
    {
        var enrollment = Guid.NewGuid();
        var version = Guid.NewGuid();
        var lesson = Guid.NewGuid();
        var session = Guid.NewGuid();
        var progress = StudyPlanProgress.Calculate(
            Today,
            [],
            [],
            [],
            [
                new(
                    enrollment,
                    version,
                    Guid.NewGuid(),
                    "First new",
                    null,
                    0,
                    0
                ),
                new(enrollment, version, lesson, "In progress", session, 4, 1),
                new(
                    enrollment,
                    version,
                    Guid.NewGuid(),
                    "Second new",
                    null,
                    0,
                    0
                ),
                new(
                    enrollment,
                    version,
                    Guid.NewGuid(),
                    "No required activities",
                    Guid.NewGuid(),
                    0,
                    0
                ),
                new(
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    Guid.NewGuid(),
                    "Other course",
                    null,
                    0,
                    0
                ),
            ]
        );
        var tasks = progress.CourseTasks;
        Equal(4, tasks.Count);
        Equal("First new", tasks[0].Title);
        Equal($"khoa-hoc/{version:D}/{lesson:D}/{session:D}", tasks[1].Id);
        Equal(0.25m, progress.Active[tasks[1].CompletionKey]);
        Equal(1m, progress.Active[tasks[2].CompletionKey]);
        Equal("Other course", tasks[3].Title);
    }
}
