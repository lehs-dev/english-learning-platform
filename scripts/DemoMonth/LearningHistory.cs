using EStudy.Application.Classroom;
using EStudy.Application.Engagement.Planning;
using EStudy.Application.Learning.Attempts;
using EStudy.Application.Retention.Cards;
using EStudy.Domain.Retention;

internal sealed class LearningHistory(
    Month month,
    LearningContent library,
    Classrooms classes
)
{
    private readonly CancellationToken ct = CancellationToken.None;
    private readonly Dictionary<long, long> questionIds = [];

    private async Task Learn(
        Guid id,
        int day,
        int minute,
        long lesson,
        long? task = null,
        bool pause = false
    )
    {
        var item = library.answers[lesson];
        month.Clock.At(day, minute);
        var a = await month
            .Use<AttemptService>()
            .StartAsync(
                id,
                new(lesson, Guid.NewGuid(), item.Mode, StudyTaskId: task),
                ct
            );
        if (!pause)
        {
            if (!questionIds.TryGetValue(lesson, out var block))
                questionIds[lesson] = block = (
                    await month
                        .Use<AttemptService>()
                        .ReadAsync(id, a.AttemptId, ct)
                )
                    .Blocks.Last()
                    .BlockId;
            bool correct = month.random.Next(100) < 81;
            short? choice =
                item.Correct == 0 ? null
                : correct ? item.Correct
                : (short)(3 - item.Correct);
            month.Clock.At(day, minute + month.random.Next(1, 5));
            a = await month
                .Use<AttemptService>()
                .ApplyAsync(
                    id,
                    new(
                        a.AttemptId,
                        $"answer-{a.AttemptId}",
                        "Answer",
                        a.Stamp,
                        block,
                        choice,
                        choice != null ? null
                            : correct ? item.Answer
                            : item.Error
                    ),
                    ct
                );
        }
        month.Clock.At(day, minute + 5);
        var action = pause ? "Pause" : "Complete";
        var result = await month
            .Use<AttemptService>()
            .ApplyAsync(
                id,
                new(a.AttemptId, $"finish-{a.AttemptId}", action, a.Stamp),
                ct
            );
        if (item.Mode == "Standard" && result.XpAwarded != 0)
            throw new InvalidOperationException("Unexpected classroom XP.");
    }

    internal async Task Populate()
    {
        for (int i = 0; i < month.learners.Length; i++)
        {
            if (i % 7 == 0)
                Console.WriteLine(
                    $"  Lịch học {i + 1}/{month.learners.Length}"
                );
            var id = month.learners[i];
            int start = month.joined[i];
            month.Clock.At(start, start == 0 ? 1240 + i * 7 : 445 + i);
            // Keep some free-study accounts; reserve an unfinished schedule on the main account.
            if (i % 11 != 9)
            {
                var high = i % 4 == 3;
                await month
                    .Use<PlanningService>()
                    .SetupAsync(
                        id,
                        (byte)(high ? 2 : 1),
                        (byte)(high ? 3 : 2),
                        30,
                        null,
                        ct
                    );
            }
            var deck = await month
                .Use<CardService>()
                .CreateDeckAsync(
                    id,
                    new[]
                    {
                        "Từ cần nhớ",
                        "Ôn trên xe buýt",
                        "Cuốn sổ nhỏ",
                        "Mỗi ngày một từ",
                    }[i % 4],
                    ct
                );
            var personal = await month
                .Use<CardService>()
                .CreateDeckAsync(id, "Câu nói thường ngày", ct);
            foreach (
                var sense in library
                    .senses.OrderBy(_ => month.random.Next())
                    .Take(3 + i % 5)
            )
                await month
                    .Use<CardService>()
                    .AddSenseAsync(id, deck.Id, sense, ct);
            foreach (var s in library.texts.Skip(i % 30).Take(2))
                await month
                    .Use<CardService>()
                    .AddCustomAsync(id, personal.Id, s.En, s.Vi, ct);

            for (int day = start; day <= 27; day++)
            {
                bool visit =
                    day == start
                    || (i == 0 && day >= 20)
                    || month.random.Next(100) < (35 + i % 5 * 12);
                if (visit)
                {
                    int minute = day == 0 ? 1270 : month.random.Next(570, 870);
                    month.Clock.At(day, minute);
                    var schedule = await month
                        .Use<PlanningService>()
                        .TodayAsync(id, i != 0 || day != 27, ct);
                    if (i % 11 == 9)
                        await Learn(
                            id,
                            day,
                            minute + 7,
                            library
                                .answers.Where(y => y.Value.Mode == "Typing")
                                .ElementAt((i + day) % library.texts.Count)
                                .Key
                        );
                    var count =
                        i == 0 && day == 27 ? 0 : month.random.Next(1, 5);
                    foreach (
                        var t in schedule
                            .Tasks.Where(t =>
                                t.CompletedAttemptId == null
                                && t.CancelledAt == null
                            )
                            .Take(count)
                    )
                    {
                        minute += month.random.Next(6, 14);
                        await Learn(
                            id,
                            day,
                            minute,
                            t.LessonId,
                            t.Id,
                            pause: day == 27 && i % 13 == 4 && t.SortNo == 1
                        );
                    }
                    if (day != start && (day + i) % 3 == 0 && day != 27)
                    {
                        month.Clock.At(day, 1020 + i);
                        foreach (
                            var card in await month
                                .Use<CardService>()
                                .CardsAsync(id, null, true, 3, ct)
                        )
                            await month
                                .Use<CardService>()
                                .ReviewAsync(
                                    id,
                                    card.Id,
                                    Guid.NewGuid(),
                                    (RecallRating)month.random.Next(4),
                                    card.Stamp,
                                    ct
                                );
                    }
                }
                int evening = 1110 + i;
                foreach (
                    var work in classes.courseWork.Where(x =>
                        x.Learner == i && x.Day == day
                    )
                )
                {
                    await Learn(id, day, evening, work.Lesson);
                    evening += 9;
                }
            }
        }
        if (classes.archive != null)
        {
            var c = classes.archive;
            month.Clock.At(27, 1435);
            await month
                .Use<ClassroomService>()
                .SetGateAsync(c.TeacherId, c.Id, c.Stamp, "Archived", ct);
        }
    }
}
