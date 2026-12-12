using EStudy.Core.Tests.Engagement;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Retention;

internal static class VocabularyReviewCommitCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Vocabulary review commit characterization",
            (
                "Review rechecks current ownership and revision after taking the learner lock",
                GuardedLoad
            ),
            (
                "Calculated review must match the domain transition before staging a log",
                TransitionParity
            ),
            (
                "Due review stages schedule, immutable log, XP and day qualification together",
                DueReviewCommit
            ),
            (
                "Again and an early review never grant due XP or qualify a day",
                IneligibleRewards
            ),
            (
                "Review preserves an outer transaction instead of committing it",
                OuterTransaction
            ),
            (
                "Conflicts clear tracking and dispose an owned transaction without commit",
                SaveFailures
            )
        );

    private static async Task GuardedLoad()
    {
        var days = new InMemoryStudyDays();
        var persistence = new InMemoryVocabularyReviewCommit(days);
        var card = persistence.AddCard();
        var result = InMemoryVocabularyReviewCommit.Result(card);
        var accepted = await persistence.Service.TryCommitAsync(
            days.LearnerId,
            card.Id,
            Guid.NewGuid(),
            "key",
            "hash",
            result,
            default
        );
        Equal(false, accepted);
        Equal(
            "transaction,study-day-lock,vocabulary:find,rollback",
            string.Join(',', days.Events)
        );
        Equal(0, persistence.Saves);
        Equal(0, persistence.Logs.Count);
        Equal(true, days.Transactions.Single().Disposed);
    }

    private static async Task TransitionParity()
    {
        var days = new InMemoryStudyDays();
        var persistence = new InMemoryVocabularyReviewCommit(days);
        var card = persistence.AddCard();
        var result = InMemoryVocabularyReviewCommit.Result(card) with
        {
            NextStage = 999,
        };
        await ThrowsAsync<InvalidOperationException>(() =>
            persistence.Service.TryCommitAsync(
                days.LearnerId,
                card.Id,
                card.Revision,
                "key",
                "hash",
                result,
                default
            )
        );
        Equal(0, persistence.Logs.Count);
        Equal(0, days.Grants.Count);
        Equal(false, days.Transactions.Single().Committed);
    }

    private static async Task DueReviewCommit()
    {
        var days = new InMemoryStudyDays();
        var persistence = new InMemoryVocabularyReviewCommit(days);
        var card = persistence.AddCard();
        var previous = card.Revision;
        var result = InMemoryVocabularyReviewCommit.Result(card);
        Equal(
            true,
            await persistence.Service.TryCommitAsync(
                days.LearnerId,
                card.Id,
                previous,
                "request_key",
                "payload-hash",
                result,
                default
            )
        );
        Equal(result.NextStage, card.Stage);
        Equal(result.NextDueAt, card.DueAt);
        Equal(previous, persistence.Logs.Single().PreviousRevision);
        Equal("request_key", persistence.Logs.Single().Key);
        Equal("payload-hash", persistence.Logs.Single().Hash);
        Equal(XpGrantKind.DueReview, days.Grants.Single().Grant.Kind);
        Equal(2, days.Grants.Single().Grant.Delta);
        Equal(result.Id, days.Grants.Single().SourceId);
        Equal<Guid?>(result.Id, days.Persisted.Single().QualifyingReviewLogId);
        Equal(0L, days.Persisted.Single().ActiveTicks);
        Equal<DateTimeOffset?>(null, days.Persisted.Single().CheckedInAt);
        Equal(
            true,
            days.Events.IndexOf("grant:DueReview")
                < days.Events.IndexOf("day:add")
        );
        Equal(
            true,
            days.Events.IndexOf("day:add")
                < days.Events.IndexOf("save:vocabulary")
        );
        Equal(true, days.Transactions.Single().Committed);
    }

    private static async Task IneligibleRewards()
    {
        foreach (var early in new[] { false, true })
        {
            var days = new InMemoryStudyDays();
            var persistence = new InMemoryVocabularyReviewCommit(days);
            var card = persistence.AddCard(
                early ? InMemoryStudyDays.Now.AddDays(1) : null
            );
            var result = InMemoryVocabularyReviewCommit.Result(
                card,
                early ? RecallRating.Good : RecallRating.Again
            );
            Equal(
                true,
                await persistence.Service.TryCommitAsync(
                    days.LearnerId,
                    card.Id,
                    card.Revision,
                    "key",
                    "hash",
                    result,
                    default
                )
            );
            Equal(1, persistence.Logs.Count);
            Equal(0, days.Grants.Count);
            Equal(0, days.Staged.Count);
        }
    }

    private static async Task OuterTransaction()
    {
        var days = new InMemoryStudyDays { ExternalTransaction = true };
        var persistence = new InMemoryVocabularyReviewCommit(days);
        var card = persistence.AddCard();
        var result = InMemoryVocabularyReviewCommit.Result(card);
        Equal(
            true,
            await persistence.Service.TryCommitAsync(
                days.LearnerId,
                card.Id,
                card.Revision,
                "key",
                "hash",
                result,
                default
            )
        );
        Equal("study-day-lock", days.Events[0]);
        Equal(0, days.Transactions.Count);
        Equal(true, days.HasTransaction);
        Equal(false, days.Events.Contains("commit"));
    }

    private static async Task SaveFailures()
    {
        var days = new InMemoryStudyDays();
        var persistence = new InMemoryVocabularyReviewCommit(days)
        {
            SaveSucceeds = false,
        };
        var card = persistence.AddCard();
        var result = InMemoryVocabularyReviewCommit.Result(card);
        Equal(
            false,
            await persistence.Service.TryCommitAsync(
                days.LearnerId,
                card.Id,
                card.Revision,
                "key",
                "hash",
                result,
                default
            )
        );
        Equal(
            true,
            days.Events.IndexOf("tracking:clear")
                < days.Events.IndexOf("rollback")
        );
        Equal(0, days.Grants.Count);
        Equal(0, days.Persisted.Count);
        Equal(false, days.Transactions.Single().Committed);
        Equal(true, days.Transactions.Single().Disposed);
        var failedDays = new InMemoryStudyDays();
        var failed = new InMemoryVocabularyReviewCommit(failedDays)
        {
            SaveError = new IOException("write failed"),
        };
        var failedCard = failed.AddCard();
        var failedResult = InMemoryVocabularyReviewCommit.Result(failedCard);
        await ThrowsAsync<IOException>(() =>
            failed.Service.TryCommitAsync(
                failedDays.LearnerId,
                failedCard.Id,
                failedCard.Revision,
                "key",
                "hash",
                failedResult,
                default
            )
        );
        Equal(false, failedDays.Transactions.Single().Committed);
        Equal(0, failedDays.Grants.Count);
    }
}
