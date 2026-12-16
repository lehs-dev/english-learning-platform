using EStudy.Application.Retention;
using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.SelfStudy;

internal static class VocabularyBankCharacterizationTests
{
    private static readonly Guid Learner = Guid.Parse(
        "13131313-1313-1313-1313-131313131313"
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
            "Vocabulary-bank characterization",
            (
                "Vocabulary audio retains local asset identity and independent source attribution",
                () => Sync(AudioSource)
            ),
            (
                "Saving vocabulary suspends removed cards and normalizes saved sets and history",
                SaveBank
            ),
            (
                "Bank writes require onboarding and reject normalized duplicate set names",
                Validation
            ),
            (
                "Unavailable dictionary entries return the existing bank conflict",
                MissingEntry
            ),
            (
                "Rejected bank writes roll back cards and profile without committing",
                RejectedWrite
            ),
            (
                "Review activities admit only due saved vocabulary",
                ReviewEligibility
            ),
            (
                "Authored vocabulary questions are reused only while their definition is unchanged",
                AuthoredQuestions
            ),
            (
                "Custom-set activities preserve exact term selection without reading saved cards",
                CustomSet
            )
        );

    private static InMemoryLearnerStudy Create()
    {
        var store = new InMemoryLearnerStudy();
        var words = new[]
        {
            ("hello", "xin chào"),
            ("world", "thế giới"),
            ("book", "sách"),
        };
        foreach (var (term, meaning) in words)
        {
            var entry = VocabularyEntry.Create(
                Guid.NewGuid(),
                "en",
                term,
                term,
                meaning,
                new VocabularyLicense("test", "test", "test", "test"),
                Guid.NewGuid()
            );
            store.Entries.Add(entry.Id, entry);
            var word = new VocabularyWord(
                term,
                term,
                meaning,
                null,
                null,
                "noun",
                null,
                null,
                "Daily life",
                "A1",
                null,
                null,
                null,
                null,
                false,
                false,
                entry.Id
            );
            store.Words = [.. store.Words, word];
            store.Originals[word.Id] = word;
        }
        store.Template = new(
            "tu-vung",
            "tu-vung",
            "Vocabulary",
            "Words",
            "A1",
            "meaning",
            1,
            []
        );
        return store;
    }

    private static VocabularyBankService Service(InMemoryLearnerStudy store) =>
        new(store, store, store, new TestClock(Now));

    private static VocabularyStudyActivityService Activities(
        InMemoryLearnerStudy store
    ) => new(store, store, store);

    private static VocabularyEntry Entry(
        InMemoryLearnerStudy store,
        string term
    ) =>
        store.Entries[
            store.Words.Single(word => word.En == term).EntryId!.Value
        ];

    private static LearnerVocabulary Card(
        InMemoryLearnerStudy store,
        string term
    )
    {
        var card = LearnerVocabulary.Add(
            Guid.NewGuid(),
            Learner,
            Entry(store, term),
            Guid.NewGuid(),
            Now.AddDays(-1)
        );
        store.Cards.Add(card);
        return card;
    }

    private static void AudioSource()
    {
        var asset = Guid.NewGuid();
        var path = $"/api/v1/media/{asset:D}";
        Equal(path, VocabularyAudioPath.Format(asset));
        Equal<Guid?>(asset, VocabularyAudioPath.Parse(path));
        foreach (
            var invalid in new string?[]
            {
                null,
                "https://example.com" + path,
                path + "?q=1",
                $"/api/v1/media/{Guid.Empty:D}",
            }
        )
            Equal<Guid?>(null, VocabularyAudioPath.Parse(invalid));
        var license = new VocabularyLicense(
            "entry",
            "license",
            "author",
            "evidence"
        );
        VocabularyEntry WithAudio(Guid id) =>
            VocabularyEntry.Create(
                Guid.NewGuid(),
                "en",
                "noun",
                "sample",
                "mẫu",
                license,
                Guid.NewGuid(),
                audio: new VocabularyAudio(
                    id,
                    "US",
                    license with
                    {
                        Source = "recording",
                    }
                )
            );
        var word = WithAudio(asset);
        Equal("entry", word.Source);
        Equal("recording", word.AudioSource);
        Equal<Guid?>(asset, word.AudioAssetId);
        try
        {
            WithAudio(Guid.Empty);
            throw new InvalidOperationException(
                "An empty audio asset was accepted."
            );
        }
        catch (DomainException error)
        {
            Equal("retention.invalid_audio_url", error.Code);
        }
    }

    private static async Task SaveBank()
    {
        var store = Create();
        Card(store, "hello");
        var removed = Card(store, "world");
        var setId = Guid.NewGuid().ToString();
        await Service(store)
            .SaveBankAsync(
                Learner,
                new(
                    ["HELLO", "hello", "book"],
                    [new(setId, "  Daily words  ", ["book", "world", "hello"])],
                    ["HELLO", "hello", "world"]
                ),
                default
            );
        Equal(
            true,
            store.Cards.Single(card => card.Id == removed.Id).IsSuspended
        );
        Equal(2, store.Cards.Count(card => !card.IsSuspended));
        Equal("Daily words", store.Profile.Sets.Single().Name);
        Equal(
            "book,hello",
            string.Join(',', store.Profile.Sets.Single().Words)
        );
        Equal("hello,world", string.Join(',', store.Profile.DictionaryHistory));
        Equal(true, store.Profile.BankMigrated);
        Equal(1, store.Commits);
    }

    private static async Task Validation()
    {
        var store = Create();
        store.Profile = LearnerStudyProfilePolicy.CreateDefault(
            "Learner",
            false
        );
        await UseCaseErrorAsync(403, "academic.onboarding_required", () =>
            Service(store).SaveBankAsync(Learner, new([], null, null), default)
        );
        Equal(0, store.SavedCardReads);
        store.Profile = LearnerStudyProfilePolicy.CreateDefault(
            "Learner",
            true
        );
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            Service(store)
                .SaveBankAsync(
                    Learner,
                    new(
                        ["hello"],
                        [
                            new(Guid.NewGuid().ToString(), "Café", []),
                            new(Guid.NewGuid().ToString(), "cafe", []),
                        ],
                        null
                    ),
                    default
                )
        );
        Equal(0, store.Cards.Count);
        Equal(0, store.Commits);
        Equal(true, store.LastTransaction!.Disposed);
    }

    private static async Task MissingEntry()
    {
        var store = Create();
        store.Entries.Remove(Entry(store, "book").Id);
        await UseCaseErrorAsync(409, "retention.bank_changed", () =>
            Service(store)
                .SaveBankAsync(Learner, new(["book"], null, null), default)
        );
        Equal(0, store.Writes);
        Equal(0, store.Commits);
    }

    private static async Task RejectedWrite()
    {
        var store = Create();
        Card(store, "hello");
        store.RejectSave = true;
        await UseCaseErrorAsync(409, "retention.bank_changed", () =>
            Service(store).SaveBankAsync(Learner, new([], null, null), default)
        );
        Equal(false, store.Cards.Single().IsSuspended);
        Equal(false, store.Profile.BankMigrated);
        Equal(0, store.Commits);
        Equal(false, store.LastTransaction!.Committed);
        Equal(true, store.LastTransaction.Disposed);
    }

    private static async Task ReviewEligibility()
    {
        var store = Create();
        Card(store, "hello");
        var future = Card(store, "world");
        future.ImportSchedule(new(1, Now.AddDays(1)), null, Guid.NewGuid());
        var request = new StartStudySessionRequest(
            "tu-vung/review",
            "review",
            "Study",
            false,
            null,
            ["hello"]
        );
        var activity = await Activities(store)
            .ResolveAsync(Learner, request, store.Profile, Now, default);
        Equal("hello", activity.Items.Single().Id);
        Equal("rating", activity.Items.Single().Type);
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            Activities(store)
                .ResolveAsync(
                    Learner,
                    request with
                    {
                        WordIds = ["world"],
                    },
                    store.Profile,
                    Now,
                    default
                )
        );
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            Activities(store)
                .ResolveAsync(
                    Learner,
                    request with
                    {
                        ActivityId = "tu-vung/saved",
                    },
                    store.Profile,
                    Now,
                    default
                )
        );
    }

    private static async Task AuthoredQuestions()
    {
        var store = Create();
        var original = VocabularyPracticeFactory.Create(
            store.Words[0],
            store.Words,
            "meaning"
        ) with
        {
            Explanation = "Authored explanation",
        };
        store.Template = store.Template! with { Items = [original] };
        var request = new StartStudySessionRequest(
            "tu-vung/cot-loi",
            "meaning",
            "Study",
            false,
            null,
            ["hello"]
        );
        var activity = await Activities(store)
            .ResolveAsync(Learner, request, store.Profile, Now, default);
        Equal("Authored explanation", activity.Items.Single().Explanation);
        store.Words[0] = store.Words[0] with { Vi = "chào bạn" };
        activity = await Activities(store)
            .ResolveAsync(Learner, request, store.Profile, Now, default);
        Equal("chào bạn", activity.Items.Single().Correct);
        Equal("tu-vung/cot-loi", activity.CompletionKey);
        Equal(0, store.SavedCardReads);
    }

    private static async Task CustomSet()
    {
        var store = Create();
        var setId = Guid.NewGuid().ToString();
        store.Profile.Sets = [new(setId, "Words", ["hello"])];
        var request = new StartStudySessionRequest(
            "tu-vung/set-" + setId,
            "meaning",
            "Study",
            false,
            null,
            ["hello"]
        );
        await Activities(store)
            .ResolveAsync(Learner, request, store.Profile, Now, default);
        await UseCaseErrorAsync(400, "academic.invalid", () =>
            Activities(store)
                .ResolveAsync(
                    Learner,
                    request with
                    {
                        WordIds = ["world"],
                    },
                    store.Profile,
                    Now,
                    default
                )
        );
        Equal(0, store.SavedCardReads);
    }
}
