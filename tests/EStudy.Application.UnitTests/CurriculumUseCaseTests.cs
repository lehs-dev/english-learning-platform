using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Domain.Learning;

namespace EStudy.Application.UnitTests;

public sealed class CurriculumUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 3, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ListPassesCurrentTimeAndLevelAndReturnsOnlyTheRequestedPage()
    {
        var store = new Store();
        var selection = await Choose(store, store.First.Id);
        var result = await store.Service.ListAsync(store.Learner, " a1 ", 2, default);

        Assert.Equal(store.Learner.Id, result.AccountId);
        Assert.Equal(selection.Selection, result.Selection);
        Assert.Equal((ProficiencyLevel.A1, Now, 20, 21), store.ListArguments);
        Assert.Equal(20, result.Items.Count);
        Assert.True(result.HasMore);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task DetailSelectsFirstAvailableUncompletedItemWithoutChangingSelection()
    {
        var store = new Store();
        var chapter = store.Chapter;
        var result = await store.Service.DetailAsync(store.Learner, store.First.Id, chapter.Id, default);

        Assert.Null(result.Selection);
        Assert.Equal(chapter.Id, result.SelectedChapterId);
        Assert.Equal(chapter.Items[2].Id, result.NextItemId);
        Assert.Same(chapter, Assert.Single(result.Chapters));
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task UnknownChapterAndOversizedVersionAreDistinctControlledErrors()
    {
        var store = new Store();
        var missing = await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.DetailAsync(store.Learner, store.First.Id, Guid.NewGuid(), default));
        Assert.Equal(404, missing.Status);
        Assert.Equal("curriculum.chapter_not_found", missing.Code);

        store.Chapters = Enumerable.Repeat(store.Chapter, CurriculumUseCases.MaxDetailChapters + 1).ToArray();
        var oversized = await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.DetailAsync(store.Learner, store.First.Id, null, default));
        Assert.Equal(409, oversized.Status);
        Assert.Equal("curriculum.content_limit", oversized.Code);
    }

    [Fact]
    public async Task SelectAndSwitchPreserveHistoryAndCheckPreconditionsUnderLock()
    {
        var store = new Store();
        var selected = await Choose(store, store.First.Id);
        Assert.Equal(store.Learner.Id, selected.AccountId);
        Assert.Equal(store.First.Id, selected.Selection.CurriculumVersionId);
        Assert.Equal(Now, selected.Selection.SelectedAt);

        var conflict = await Assert.ThrowsAsync<UseCaseException>(() => Choose(store, store.Second.Id));
        Assert.Equal(409, conflict.Status);
        Assert.Equal("curriculum.selection_changed", conflict.Code);
        Assert.Equal(1, store.VersionLookups);
        Assert.Equal(1, store.Commits);

        var replay = await Choose(store, store.First.Id, selected.Selection.Id);
        Assert.Equal(selected, replay);
        Assert.Equal(1, store.Commits);

        var replacement = await Choose(store, store.Second.Id, selected.Selection.Id);
        Assert.Equal(store.Second.Id, replacement.Selection.CurriculumVersionId);
        Assert.Equal(new[] { selected.Selection.Id, replacement.Selection.Id }, store.Saved.Select(row => row.Id));
        Assert.Equal(Now, store.Saved[0].EndedAt);
        Assert.Null(store.Saved[1].EndedAt);
        Assert.Equal(3, store.Commits);
    }

    [Fact]
    public async Task AccountMismatchAndUnavailableVersionCannotChangeSelection()
    {
        var store = new Store();
        var mismatch = await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.SelectAsync(store.Learner, store.First.Id, Guid.NewGuid(), null, default));
        Assert.Equal("curriculum.account_changed", mismatch.Code);
        Assert.Equal(0, store.Transactions);

        var selected = await Choose(store, store.First.Id);
        var unavailable = await Assert.ThrowsAsync<UseCaseException>(() => Choose(store, Guid.NewGuid(), selected.Selection.Id));
        Assert.Equal(404, unavailable.Status);
        Assert.Equal("curriculum.version_not_found", unavailable.Code);
        Assert.Null(Assert.Single(store.Saved).EndedAt);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task LaunchUsesActiveSelectionAndExactChapterItemAndReturnsTheCanonicalTarget()
    {
        var store = new Store();
        var chosen = await Choose(store, store.First.Id);
        var chapter = store.Chapter;
        var item = chapter.Items[2];
        var valid = await store.Service.ResolveLaunchAsync(store.Learner, store.First.Id, chapter.Id, item.Id, default);
        Assert.Equal(store.Learner.Id, valid.AccountId);
        Assert.Equal(store.Target, valid.Target);
        Assert.Equal((store.Learner.Id, store.First.Id, chapter.Id, item.Id, Now), store.LaunchArguments);

        var noMatch = await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.ResolveLaunchAsync(store.Learner, store.First.Id, Guid.NewGuid(), item.Id, default));
        var foreign = await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.ResolveLaunchAsync(store.Other, store.First.Id, chapter.Id, item.Id, default));
        Assert.Equal(404, noMatch.Status);
        Assert.Equal(noMatch.Code, foreign.Code);

        await Choose(store, store.Second.Id, chosen.Selection.Id);
        var historical = await store.Service.DetailAsync(store.Learner, store.First.Id, chapter.Id, default);
        Assert.Equal(store.First.Id, historical.Version.Id);
        Assert.Equal(store.Second.Id, historical.Selection?.CurriculumVersionId);
        var notActive = await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.ResolveLaunchAsync(store.Learner, store.First.Id, chapter.Id, item.Id, default));
        Assert.Equal(noMatch.Code, notActive.Code);
    }

    [Fact]
    public async Task IncompleteProfileCannotReadOrChangeCurriculum()
    {
        var store = new Store { HasProfile = false };
        Func<Task>[] operations =
        [
            () => store.Service.ListAsync(store.Learner, null, 1, default),
            () => store.Service.DetailAsync(store.Learner, store.First.Id, null, default),
            () => Choose(store, store.First.Id),
            () => store.Service.ResolveLaunchAsync(store.Learner, store.First.Id, store.Chapter.Id, store.Chapter.Items[2].Id, default)
        ];
        foreach (var operation in operations)
            Assert.Equal("profile.onboarding_required", (await Assert.ThrowsAsync<UseCaseException>(operation)).Code);
        Assert.Equal(0, store.Transactions);
        Assert.Equal(0, store.Reads);
    }

    private static Task<CurriculumSelectionView> Choose(Store store, Guid versionId, Guid? previous = null) =>
        store.Service.SelectAsync(store.Learner, versionId, store.Learner.Id, previous, default);

    private sealed class Store : ICurriculumQueries, ICurriculumSelections, IUnitOfWork, ILearningProfileRepository
    {
        private bool _locked;
        public Actor Learner { get; } = new(Guid.NewGuid(), new HashSet<string>());
        public Actor Other { get; } = new(Guid.NewGuid(), new HashSet<string>());
        public CurriculumVersion First { get; } = Publish("Travel");
        public CurriculumVersion Second { get; } = Publish("Food");
        public CurriculumChapterDto Chapter { get; } = new(Guid.NewGuid(), "Travel basics", 1,
        [
            new(Guid.NewGuid(), "Read the signs", 1, "SentenceLesson", true, true, true),
            new(Guid.NewGuid(), "Articles", 2, "GrammarLesson", false, false, false),
            new(Guid.NewGuid(), "Find the platform", 3, "SentenceLesson", true, false, false)
        ]);
        public IReadOnlyList<CurriculumChapterDto>? Chapters { get; set; }
        public CurriculumLaunchTarget Target { get; } = new("SentenceLesson", Guid.NewGuid(), Guid.NewGuid(), null, null, Guid.NewGuid());
        public List<LearnerPathSelection> Saved { get; } = [];
        public (ProficiencyLevel? Level, DateTimeOffset At, int Offset, int Take) ListArguments { get; private set; }
        public (Guid LearnerId, Guid VersionId, Guid ChapterId, Guid ItemId, DateTimeOffset At) LaunchArguments { get; private set; }
        public bool HasProfile { get; init; } = true;
        public int Reads { get; private set; }
        public int VersionLookups { get; private set; }
        public int Transactions { get; private set; }
        public int Commits { get; private set; }
        public CurriculumUseCases Service => new(this, this, this, new LearnerOnboarding(this), new Clock());

        public Task<IReadOnlyList<CurriculumSummaryDto>> ListAsync(ProficiencyLevel? level, DateTimeOffset now, int offset, int take,
            CancellationToken ct)
        {
            Reads++;
            ListArguments = (level, now, offset, take);
            return Task.FromResult<IReadOnlyList<CurriculumSummaryDto>>(Enumerable.Range(0, take).Select(i =>
                new CurriculumSummaryDto(Guid.NewGuid(), Guid.NewGuid(), 1, "Path " + i, "A1")).ToArray());
        }

        public Task<PathSelectionDto?> ActiveSelectionAsync(Guid learnerId, CancellationToken ct)
        {
            Reads++;
            var selection = Saved.SingleOrDefault(row => row.LearnerId == learnerId && row.EndedAt is null);
            return Task.FromResult<PathSelectionDto?>(selection is null ? null :
                new(selection.Id, selection.CurriculumVersionId, selection.SelectedAt));
        }

        public Task<CurriculumDetailData?> DetailAsync(Guid learnerId, Guid versionId, DateTimeOffset now, CancellationToken ct)
        {
            Reads++;
            if (versionId != First.Id || learnerId != Learner.Id)
                return Task.FromResult<CurriculumDetailData?>(null);
            return Task.FromResult<CurriculumDetailData?>(new(
                new(First.Id, First.PathId, First.Number, First.Title, First.Level.ToString()), Chapters ?? [Chapter]));
        }

        public Task<CurriculumLaunchTarget?> FindLaunchTargetAsync(Guid learnerId, Guid versionId, Guid chapterId, Guid itemId,
            DateTimeOffset now, CancellationToken ct)
        {
            Reads++;
            LaunchArguments = (learnerId, versionId, chapterId, itemId, now);
            return Task.FromResult<CurriculumLaunchTarget?>(chapterId == Chapter.Id && itemId == Chapter.Items[2].Id &&
                Saved.Any(row => row.LearnerId == learnerId && row.CurriculumVersionId == versionId && row.EndedAt is null)
                    ? Target : null);
        }

        public Task<LearnerPathSelection?> FindActiveAsync(Guid learnerId, CancellationToken ct)
        {
            Assert.True(_locked);
            return Task.FromResult(Saved.SingleOrDefault(row => row.LearnerId == learnerId && row.EndedAt is null));
        }

        public Task<CurriculumVersion?> FindSelectableVersionAsync(Guid versionId, DateTimeOffset now, CancellationToken ct)
        {
            Assert.True(_locked);
            VersionLookups++;
            return Task.FromResult(new[] { First, Second }.SingleOrDefault(version => version.Id == versionId));
        }

        public async Task<T> InTransactionAsync<T>(Guid learnerId, Func<Task<T>> operation, CancellationToken ct)
        {
            Assert.Equal(Learner.Id, learnerId);
            Transactions++;
            _locked = true;
            try
            {
                return await operation();
            }
            finally { _locked = false; }
        }

        public void Add(LearnerPathSelection selection)
        {
            Assert.True(_locked);
            Assert.DoesNotContain(Saved, row => row.LearnerId == selection.LearnerId && row.EndedAt is null);
            Saved.Add(selection);
        }

        public Task CommitAsync(CancellationToken ct)
        {
            Assert.True(_locked);
            Commits++;
            return Task.CompletedTask;
        }

        public Task CommitReorderAsync(Guid courseId, CancellationToken ct) => throw new NotSupportedException();
        public Task<LearningProfile?> FindAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(HasProfile);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(true);
        public void Add(LearningProfile profile) => throw new NotSupportedException();

        private static CurriculumVersion Publish(string title)
        {
            var path = CurriculumVersion.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), 1, title, ProficiencyLevel.A1);
            var chapterId = Guid.NewGuid();
            path.AddChapter(chapterId, Guid.NewGuid(), title + " basics");
            path.AddItem(chapterId, Guid.NewGuid(), Guid.NewGuid(), CurriculumResource.SentenceLesson(Guid.NewGuid(), Guid.NewGuid()));
            path.Publish(Now.AddMinutes(-1));
            return path;
        }
    }

    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
