using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;

namespace EStudy.Application.UnitTests;

public sealed class VocabularyUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 7, 20, 0, TimeSpan.Zero);

    [Fact]
    public async Task RepeatedAddPreservesIdentityScheduleAndRevision()
    {
        var store = new Store();
        var actor = Actor();
        var service = Service(store);
        var first = await service.AddAsync(actor, store.Entry.Id, new(actor.Id), default);
        var second = await service.AddAsync(actor, store.Entry.Id, new(actor.Id), default);
        Assert.Equal(first, second);
        Assert.Equal(Now, first.DueAt);
        Assert.Equal(0, first.Stage);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task LosingUniqueRaceReturnsExactWinner()
    {
        var store = new Store { Race = true };
        var actor = Actor();
        var first = await Service(store).AddAsync(actor, store.Entry.Id, new(actor.Id), default);
        Assert.Equal(store.Rows.Single().Id, first.Id);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task DifferentSensesAndLearnersDoNotDeduplicateEachOther()
    {
        var store = new Store();
        var a = Actor();
        var b = Actor();
        var service = Service(store);
        var first = await service.AddAsync(a, store.Entry.Id, new(a.Id), default);
        var otherSense = await service.AddAsync(a, store.Second.Id, new(a.Id), default);
        var otherOwner = await service.AddAsync(b, store.Entry.Id, new(b.Id), default);
        Assert.Equal(3, store.Rows.Select(x => x.Id).Distinct().Count());
        Assert.NotEqual(first.Id, otherSense.Id);
        Assert.NotEqual(first.Id, otherOwner.Id);
        Assert.Equal(2, (await service.BankAsync(a, 1, default)).Items.Count);
        Assert.Single((await service.BankAsync(b, 1, default)).Items);
    }

    [Fact]
    public async Task StaleAccountMissingEntryAndIncompleteProfileCannotWrite()
    {
        var store = new Store();
        var a = Actor();
        var service = Service(store);
        Assert.Equal("retention.account_changed", (await Assert.ThrowsAsync<UseCaseException>(() =>
            service.AddAsync(a, store.Entry.Id, new(Guid.NewGuid()), default))).Code);
        Assert.Equal(404, (await Assert.ThrowsAsync<UseCaseException>(() =>
            service.AddAsync(a, Guid.NewGuid(), new(a.Id), default))).Status);
        store.Eligible = false;
        Assert.Equal(403, (await Assert.ThrowsAsync<UseCaseException>(() =>
            service.BankAsync(a, 1, default))).Status);
        store.Eligible = true;
        store.HasProfile = false;
        Assert.Equal(403, (await Assert.ThrowsAsync<UseCaseException>(() =>
            service.AddAsync(a, store.Entry.Id, new(a.Id), default))).Status);
        Assert.Empty(store.Rows);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task SearchReturnsDistinctSensesAndValidatesBoundaries()
    {
        var store = new Store();
        var actor = Actor();
        var service = Service(store);
        var page = await service.EntriesAsync(actor, "  BANK ", 1, default);
        Assert.Equal(2, page.Items.Count);
        Assert.All(page.Items, entry =>
        {
            var payload = JsonSerializer.SerializeToElement(entry, JsonSerializerOptions.Web);
            Assert.Equal("Fixture author", payload.GetProperty("attribution").GetString());
            Assert.False(payload.TryGetProperty("licenseEvidence", out _));
            Assert.False(payload.TryGetProperty("audioLicenseEvidence", out _));
        });
        Assert.Empty((await service.EntriesAsync(actor, "missing", 1, default)).Items);
        Assert.Equal(400, (await Assert.ThrowsAsync<UseCaseException>(() => service.EntriesAsync(actor, "bank", 0, default))).Status);
        Assert.Equal(400, (await Assert.ThrowsAsync<UseCaseException>(() => service.EntriesAsync(actor, new string('x', 201), 1, default))).Status);
        Assert.Equal(400, (await Assert.ThrowsAsync<UseCaseException>(() => service.EntriesAsync(actor, "\u0000", 1, default))).Status);
    }

    private static Actor Actor() => new(Guid.NewGuid(), new HashSet<string>());
    private static VocabularyUseCases Service(Store store) => new(store, store, store, new LearnerOnboarding(store), new Clock());
    private sealed class Clock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Store : IVocabularyRepository, IVocabularyQueries, IVocabularyUnitOfWork, ILearningProfileRepository
    {
        public VocabularyEntry Entry { get; } = Sense("first");
        public VocabularyEntry Second { get; } = Sense("second");
        public bool Eligible { get; set; } = true;
        public bool HasProfile { get; set; } = true;
        public bool Race { get; set; }
        public int Commits { get; private set; }
        public List<LearnerVocabulary> Rows { get; } = [];
        private LearnerVocabulary? _pending;

        private static VocabularyEntry Sense(string key) => VocabularyEntry.Create(Guid.NewGuid(), "en", key,
            "bank", "Synthetic " + key, "Synthetic test", "test-only", "Fixture author", "fixture evidence", Guid.NewGuid());
        public Task<VocabularyEntry?> FindEntryAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<VocabularyEntry?>(new[] { Entry, Second }.SingleOrDefault(e => e.Id == id));
        public Task<LearnerVocabulary?> FindAsync(Guid userId, Guid entryId, CancellationToken ct) =>
            Task.FromResult(Rows.SingleOrDefault(x => x.UserId == userId && x.EntryId == entryId));
        public void Add(LearnerVocabulary item) => _pending = item;
        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            if (Race)
            {
                var pending = _pending!;
                Rows.Add(LearnerVocabulary.Add(Guid.NewGuid(), pending.UserId,
                    new[] { Entry, Second }.Single(e => e.Id == pending.EntryId), Guid.NewGuid(), Now));
                _pending = null;
                throw new UseCaseException(409, "retention.already_added", "Already added.");
            }
            Rows.Add(_pending!);
            _pending = null;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<VocabularyEntryDto>> EntriesAsync(string? languageCode, string? prefix, int skip, int take, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<VocabularyEntryDto>>(new[] { Entry, Second }
                .Where(e => (languageCode is null || e.LanguageCode == languageCode) &&
                    (prefix is null || e.NormalizedTerm.StartsWith(prefix, StringComparison.Ordinal)))
                .Skip(skip).Take(take).Select(VocabularyUseCases.ToDto).ToArray());
        public Task<IReadOnlyList<BankItemDto>> BankAsync(Guid userId, int skip, int take, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<BankItemDto>>(Rows.Where(x => x.UserId == userId).Skip(skip).Take(take)
                .Select(x => new BankItemDto(VocabularyUseCases.ToDto(x),
                    VocabularyUseCases.ToDto(new[] { Entry, Second }.Single(e => e.Id == x.EntryId)))).ToArray());
        Task<LearningProfile?> ILearningProfileRepository.FindAsync(Guid userId, CancellationToken ct) => Task.FromResult<LearningProfile?>(null);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(HasProfile);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(Eligible);
        public void Add(LearningProfile profile) => throw new NotSupportedException();
    }
}
