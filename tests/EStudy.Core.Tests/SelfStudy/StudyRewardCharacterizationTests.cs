using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Application.SelfStudy;
using EStudy.Core.Tests.Engagement;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.SelfStudy;

internal static class StudyRewardCharacterizationTests
{
    private static readonly Guid Learner = Guid.Parse(
        "31313131-3131-3131-3131-313131313131"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Study-reward characterization",
            (
                "Completion rewards deduplicate by learner and completion while excluding retry and review modes",
                CompletionRewards
            ),
            (
                "Study review rejects missing and future-due cards before recording a review",
                ReviewEligibility
            ),
            (
                "Study review retains its stable request key, revision and due-review reward",
                ReviewIntegration
            )
        );

    private static SelfStudySession Session(
        string key = "grammar/a1",
        string mode = "choice",
        bool retry = false
    )
    {
        var session = SelfStudySession.Start(
            new(key, key, "Grammar", "Lesson", "A1", mode, 1, []),
            "Study",
            retry,
            Now
        );
        session.Apply(new("finish", null, null, false, null), Now, null);
        return session;
    }

    private static async Task CompletionRewards()
    {
        var ledger = new InMemoryStudyRewards();
        var service = new StudyCompletionRewardService(ledger);
        Equal(20, await service.GrantAsync(Learner, Session(), Now, default));
        Equal(0, await service.GrantAsync(Learner, Session(), Now, default));
        Equal(
            20,
            await service.GrantAsync(Guid.NewGuid(), Session(), Now, default)
        );
        var reads = ledger.Reads;
        Equal(
            0,
            await service.GrantAsync(
                Learner,
                Session(retry: true),
                Now,
                default
            )
        );
        Equal(
            0,
            await service.GrantAsync(
                Learner,
                Session(mode: "review"),
                Now,
                default
            )
        );
        Equal(
            0,
            await service.GrantAsync(
                Learner,
                Session("tu-vung/set-personal"),
                Now,
                default
            )
        );
        Equal(reads, ledger.Reads);
        Equal(2, ledger.Grants.Count);
    }

    private static (
        StudyVocabularyReviewService Service,
        InMemoryStudyReviews Store
    ) ReviewService()
    {
        var store = new InMemoryStudyReviews();
        var profile = new InMemoryLearnerStudy
        {
            Learning = LearningProfile.Create(
                Learner,
                ProficiencyLevel.A1,
                "Study",
                "US",
                15,
                "Asia/Ho_Chi_Minh",
                "Anonymous",
                null,
                Guid.NewGuid(),
                Now
            ),
        };
        var studyDays = new InMemoryStudyDays();
        var commit = new VocabularyReviewCommitService(
            store,
            studyDays.Service,
            studyDays
        );
        var reviews = new VocabularyReviewService(
            null!,
            store,
            commit,
            new LearnerOnboardingService(profile),
            new TestClock(Now)
        );
        return (new(store, reviews), store);
    }

    private static LearnerVocabulary Card()
    {
        var entry = VocabularyEntry.Create(
            Guid.NewGuid(),
            "en",
            "hello",
            "hello",
            "xin chào",
            new VocabularyLicense("test", "test", "test", "test"),
            Guid.NewGuid()
        );
        return LearnerVocabulary.Add(
            Guid.NewGuid(),
            Learner,
            entry,
            Guid.NewGuid(),
            Now.AddDays(-1)
        );
    }

    private static async Task ReviewEligibility()
    {
        var (service, store) = ReviewService();
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.RecordAsync(
                Learner,
                Guid.NewGuid(),
                "hello",
                RecallRating.Good,
                Now,
                default
            )
        );
        store.Card = Card();
        store.Card.ImportSchedule(new(1, Now.AddDays(1)), null, Guid.NewGuid());
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            service.RecordAsync(
                Learner,
                Guid.NewGuid(),
                "hello",
                RecallRating.Good,
                Now,
                default
            )
        );
        Equal(0, store.Writes);
    }

    private static async Task ReviewIntegration()
    {
        var (service, store) = ReviewService();
        store.Card = Card();
        var sessionId = Guid.NewGuid();
        var previousDueAt = store.Card.DueAt;
        var xp = await service.RecordAsync(
            Learner,
            sessionId,
            "hello",
            RecallRating.Good,
            Now,
            default
        );
        Equal(2, xp);
        Equal(1, store.Writes);
        Equal(
            StudyReviewIdentity.RequestKey(sessionId, "hello"),
            store.RequestKey
        );
        Equal("Good", store.Result!.Rating);
        Equal(previousDueAt, store.Result.PreviousDueAt);
        Equal(store.Card.DueAt, store.Result.NextDueAt);
    }
}
