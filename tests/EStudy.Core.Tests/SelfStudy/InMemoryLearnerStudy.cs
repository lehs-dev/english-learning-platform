using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;

namespace EStudy.Core.Tests.SelfStudy;

internal sealed class InMemoryLearnerStudy
    : ILearnerStudyProfileStore,
        ILearnerStudyPreferencePersistence,
        ILearningProfileRepository,
        IVocabularyBankPersistence,
        IVocabularyWordSource,
        IVocabularyActivityCatalog
{
    internal LearnerStudyProfile Profile { get; set; } =
        LearnerStudyProfilePolicy.CreateDefault("Learner", true);
    internal LearningProfile? Learning { get; set; }
    internal string DisplayName { get; private set; } = "Learner";
    internal VocabularyWord[] Words { get; set; } = [];
    internal Dictionary<Guid, VocabularyEntry> Entries { get; } = [];
    internal List<LearnerVocabulary> Cards { get; private set; } = [];
    internal StudyActivityDefinition? Template { get; set; }
    internal Dictionary<string, VocabularyWord> Originals { get; } = [];
    internal bool RejectSave { get; set; }
    internal bool FailSave { get; set; }
    internal bool? MinutesChanged { get; private set; }
    internal bool? CreatingLearningProfile { get; private set; }
    internal int Begins { get; private set; }
    internal int ProfileReads { get; private set; }
    internal int SavedCardReads { get; private set; }
    internal int Writes { get; private set; }
    internal int Commits { get; private set; }
    internal TestApplicationTransaction? LastTransaction { get; private set; }

    public IReadOnlyDictionary<string, VocabularyWord> OriginalWords =>
        Originals;

    public Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        Begins++;
        var beforeProfile = Copy(Profile);
        var beforeLearning = Copy(Learning);
        var beforeName = DisplayName;
        var beforeCards = Cards.Select(Copy).ToList();
        LastTransaction = new(
            () => Commits++,
            () =>
            {
                Profile = beforeProfile;
                Learning = beforeLearning;
                DisplayName = beforeName;
                Cards = beforeCards;
            }
        );
        return Task.FromResult<IApplicationTransaction>(LastTransaction);
    }

    public Task<LearnerStudyProfile> LoadAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        ProfileReads++;
        return Task.FromResult(Copy(Profile));
    }

    public Task StageAsync(
        Guid learnerId,
        LearnerStudyProfile profile,
        CancellationToken ct
    )
    {
        Profile = Copy(profile);
        return Task.CompletedTask;
    }

    public Task<LearningProfile?> FindAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(Learning);

    public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) =>
        Task.FromResult(Learning is not null);

    public Task<bool> CanUseLearnerProfileAsync(
        Guid userId,
        CancellationToken ct
    ) => Task.FromResult(true);

    public void Add(LearningProfile profile) => Learning = profile;

    public Task UpdateDisplayNameAsync(
        Guid learnerId,
        string displayName,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        DisplayName = displayName;
        return Task.CompletedTask;
    }

    public Task<bool> TrySavePreferencesAsync(
        Guid learnerId,
        DateTimeOffset now,
        bool minutesChanged,
        bool creatingLearningProfile,
        CancellationToken ct
    )
    {
        MinutesChanged = minutesChanged;
        CreatingLearningProfile = creatingLearningProfile;
        return TrySaveAsync(ct);
    }

    public async Task SaveAttendanceAsync(CancellationToken ct) =>
        await TrySaveAsync(ct);

    public Task<bool> TrySaveAsync(CancellationToken ct)
    {
        Writes++;
        if (FailSave)
            throw new IOException("Injected study write failure.");
        return Task.FromResult(!RejectSave);
    }

    public Task<VocabularyWord[]> WordsAsync(CancellationToken ct) =>
        Task.FromResult(Words);

    public StudyActivityDefinition? FindTemplate(string mode) => Template;

    public Task<LearnerVocabulary[]> ReadSavedCardsAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        SavedCardReads++;
        return Task.FromResult(
            Cards
                .Where(card => card.UserId == learnerId && !card.IsSuspended)
                .OrderBy(card => card.AddedAt)
                .ThenBy(card => card.Id)
                .Select(Copy)
                .ToArray()
        );
    }

    public Task<LearnerVocabulary[]> ReadCardsForUpdateAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Cards.Where(card => card.UserId == learnerId).ToArray()
        );

    public Task<VocabularyEntry[]> ReadActiveEntriesAsync(
        Guid[] entryIds,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Entries
                .Values.Where(entry =>
                    entryIds.Contains(entry.Id) && entry.RetiredAt is null
                )
                .ToArray()
        );

    public void Add(LearnerVocabulary card) => Cards.Add(card);

    private static LearnerStudyProfile Copy(LearnerStudyProfile profile) =>
        JsonSerializer.Deserialize<LearnerStudyProfile>(
            JsonSerializer.Serialize(profile)
        )!;

    private static LearningProfile? Copy(LearningProfile? profile) =>
        profile is null
            ? null
            : LearningProfile.Create(
                profile.UserId,
                profile.Level,
                profile.Goal,
                profile.Accent,
                profile.DailyMinutes,
                profile.TimeZoneId,
                profile.LeaderboardDisplayMode,
                profile.LeaderboardDisplayName,
                profile.Rev,
                profile.UpdatedAt
            );

    private LearnerVocabulary Copy(LearnerVocabulary card)
    {
        var copy = LearnerVocabulary.Add(
            card.Id,
            card.UserId,
            Entries[card.EntryId],
            Guid.NewGuid(),
            card.AddedAt
        );
        copy.ImportSchedule(
            new(card.Stage, card.DueAt),
            card.LastReviewedAt,
            Guid.NewGuid()
        );
        copy.SetSuspended(card.IsSuspended, card.Revision);
        return copy;
    }
}
