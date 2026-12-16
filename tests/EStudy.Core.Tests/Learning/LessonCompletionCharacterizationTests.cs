using EStudy.Application.Learning;
using EStudy.Core.Tests.Engagement;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Learning;

internal static class LessonCompletionCharacterizationTests
{
    private static readonly DateTimeOffset Now = InMemoryStudyDays.Now;

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Lesson completion characterization",
            (
                "Lesson completion rejects unfinished sessions before opening a transaction",
                Unfinished
            ),
            (
                "First perfect lesson qualifies the day and commits awards under the learner lock",
                FirstPerfect
            ),
            (
                "Historical completion and perfect facts prevent retroactive awards",
                HistoricalFacts
            ),
            (
                "Imperfect completion does not query or grant perfect credit",
                Imperfect
            ),
            (
                "Section award requires a newly crossed boundary with equal published composition",
                SectionBoundary
            ),
            (
                "Unknown or changed section provenance suppresses section awards",
                UncertainComposition
            ),
            (
                "Existing section completion or ledger grant is not backfilled",
                ExistingSection
            ),
            (
                "Missing logical lesson identity still qualifies the day without inventing XP",
                MissingLogicalIdentity
            ),
            (
                "Failed completion save rolls back the study-day transaction",
                FailedSave
            )
        );

    private static async Task Unfinished()
    {
        var days = new InMemoryStudyDays();
        var store = new InMemoryLessonCompletion(days);
        var service = new LessonCompletionService(store, store, days.Service);
        await ThrowsAsync<InvalidOperationException>(() =>
            service.CommitAsync(
                days.LearnerId,
                days.CreateSession(),
                null,
                default
            )
        );
        Equal(0, days.Events.Count);
    }

    private static async Task FirstPerfect()
    {
        var context = Create();
        await Commit(context);
        Equal(
            "LessonCompleted,LessonPerfect",
            string.Join(
                ",",
                context.Store.CommittedAwards.Select(grant => grant.Kind)
            )
        );
        Equal(
            context.Session.Id,
            context.Days.Persisted.Single().QualifyingSessionId
        );
        Equal(
            "security:shared,account,study-day-lock,enrollment,blocked",
            string.Join(",", context.Days.Events.Take(5))
        );
        Equal("commit", context.Days.Events[^1]);
        Equal(
            30,
            (
                await context.Service.ReadXpAsync(
                    context.Days.LearnerId,
                    context.Session.Id,
                    default
                )
            ).Sum(award => award.Delta)
        );
    }

    private static async Task HistoricalFacts()
    {
        var context = Create();
        context.Store.PriorCompletion = context.Store.PriorPerfectCompletion =
            true;
        await Commit(context);
        Equal(0, context.Store.CommittedAwards.Count);
        Equal(true, context.Days.Transactions.Single().Committed);
    }

    private static async Task Imperfect()
    {
        var context = Create(correct: false);
        await Commit(context);
        Equal(
            XpGrantKind.LessonCompleted,
            context.Store.CommittedAwards.Single().Kind
        );
        Equal(false, context.Days.Events.Contains("history:perfect"));
    }

    private static async Task SectionBoundary()
    {
        var context = CreateSection();
        var earlierSection = Guid.NewGuid();
        context.Store.Sections.Add(new(earlierSection, Guid.NewGuid()));
        context.Store.Members.AddRange(
            context
                .Store.Members.ToArray()
                .Select(member => member with { SectionId = earlierSection })
        );
        await Commit(context);
        Equal(
            XpGrantKind.SectionCompleted,
            context.Store.CommittedAwards.Single().Kind
        );
        var events = context.Days.Events;
        Equal(
            true,
            events.IndexOf("study-day-lock")
                < events.IndexOf("publication:shared")
        );
        Equal(
            true,
            events.IndexOf("publication:shared")
                < events.IndexOf("section:provenance")
        );
        Equal(
            true,
            events.IndexOf("section:history")
                < events.IndexOf("completion:save")
        );
    }

    private static async Task UncertainComposition()
    {
        var unknown = CreateSection();
        unknown.Store.UnknownProvenance = true;
        await Commit(unknown);
        Equal(0, unknown.Store.CommittedAwards.Count);
        Equal(false, unknown.Days.Events.Contains("section:versions"));

        var changed = CreateSection();
        var earlierSection = Guid.NewGuid();
        changed.Store.Sections.Add(new(earlierSection, Guid.NewGuid()));
        changed.Store.Members.Add(
            new(earlierSection, changed.Session.LessonId)
        );
        await Commit(changed);
        Equal(0, changed.Store.CommittedAwards.Count);
        Equal(false, changed.Days.Events.Contains("section:history"));

        var missing = CreateSection();
        missing.Store.Members.Add(
            new(missing.Store.Sections[0].SectionId, null)
        );
        await Commit(missing);
        Equal(0, missing.Store.CommittedAwards.Count);
    }

    private static async Task ExistingSection()
    {
        var historical = CreateSection();
        historical.Store.CompletedLessons.Add(historical.Session.LessonId);
        await Commit(historical);
        Equal(0, historical.Store.CommittedAwards.Count);

        var ledger = CreateSection();
        ledger.Store.AwardExists = true;
        await Commit(ledger);
        Equal(0, ledger.Store.CommittedAwards.Count);
        Equal(false, ledger.Days.Events.Contains("section:history"));
    }

    private static async Task MissingLogicalIdentity()
    {
        var context = Create();
        context.Store.LogicalLessonId = null;
        await Commit(context);
        Equal(0, context.Store.CommittedAwards.Count);
        Equal(
            context.Session.Id,
            context.Days.Persisted.Single().QualifyingSessionId
        );
        Equal(false, context.Days.Events.Contains("history:completion"));
    }

    private static async Task FailedSave()
    {
        var context = Create();
        context.Store.SaveError = new InvalidOperationException("Save failed.");
        await ThrowsAsync<InvalidOperationException>(() => Commit(context));
        Equal(0, context.Store.CommittedAwards.Count);
        Equal(0, context.Days.Persisted.Count);
        Equal(0, context.Days.Staged.Count);
        Equal(false, context.Days.Transactions.Single().Committed);
        Equal("rollback", context.Days.Events[^1]);
    }

    private static CompletionContext Create(bool correct = true)
    {
        var days = new InMemoryStudyDays();
        var version = CourseVersion.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Lesson completion",
            ProficiencyLevel.A1,
            Guid.NewGuid()
        );
        var lessonId = Guid.NewGuid();
        version.AddLesson(
            lessonId,
            "Lesson",
            "Instruction",
            Guid.NewGuid(),
            null,
            Guid.NewGuid(),
            Guid.NewGuid()
        );
        var exerciseId = Guid.NewGuid();
        version.AddExercise(
            lessonId,
            ExerciseType.Typing,
            "{\"prompt\":\"Type hello\"}",
            "{\"expected\":\"hello\"}",
            null,
            10,
            true,
            Guid.NewGuid(),
            Guid.NewGuid(),
            exerciseId
        );
        days.Enrollment = Enrollment.Create(
            Guid.NewGuid(),
            days.LearnerId,
            version.Id,
            Guid.NewGuid(),
            Now
        );
        var session = Session.CreateFromLesson(
            Guid.NewGuid(),
            days.Enrollment.Id,
            version,
            version.Lessons.Single(),
            SessionMode.Study,
            "start",
            "hash",
            80,
            ThresholdSource.Global,
            Guid.NewGuid(),
            Now
        );
        session.SubmitAnswer(
            exerciseId,
            session.Revision,
            "answer",
            new string('a', 64),
            correct ? "{\"text\":\"hello\"}" : "{\"text\":\"wrong\"}",
            Guid.NewGuid(),
            Guid.NewGuid(),
            Now.AddSeconds(1)
        );
        session.Complete(
            session.Revision,
            "complete",
            Guid.NewGuid(),
            Now.AddSeconds(2)
        );
        var store = new InMemoryLessonCompletion(days)
        {
            LogicalLessonId = lessonId,
        };
        return new(days, store, session, new(store, store, days.Service));
    }

    private static CompletionContext CreateSection()
    {
        var context = Create();
        context.Store.PriorCompletion = context.Store.PriorPerfectCompletion =
            true;
        context.Store.Target = new(Guid.NewGuid(), Guid.NewGuid());
        var sectionId = Guid.NewGuid();
        var priorLesson = Guid.NewGuid();
        context.Store.Sections.Add(
            new(sectionId, context.Session.CourseVersionId)
        );
        context.Store.Members.AddRange([
            new(sectionId, context.Session.LessonId),
            new(sectionId, priorLesson),
        ]);
        context.Store.CompletedLessons.Add(priorLesson);
        return context;
    }

    private static Task Commit(CompletionContext context) =>
        context.Service.CommitAsync(
            context.Days.LearnerId,
            context.Session,
            null,
            default
        );

    private sealed record CompletionContext(
        InMemoryStudyDays Days,
        InMemoryLessonCompletion Store,
        Session Session,
        LessonCompletionService Service
    );
}
