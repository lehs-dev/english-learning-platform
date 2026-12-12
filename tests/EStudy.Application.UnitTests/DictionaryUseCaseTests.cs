using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Domain.Learning;

namespace EStudy.Application.UnitTests;

public sealed class DictionaryUseCaseTests
{
    private static readonly Actor Learner = new(Guid.NewGuid(), new HashSet<string>());
    private static DictionarySense Sense(string key) => new(Guid.NewGuid(), "en", "Mivora", "mivora",
        key, "Synthetic meaning " + key, "noun", "/mɪˈvɔːrə/", null,
        "UC12 original synthetic fixture", "TEST-ONLY", "EStudy UC12 test authors", "No external source; test only", null);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!")]
    [InlineData("a\nb")]
    [InlineData("<script>")]
    [InlineData("123")]
    public async Task InvalidQueriesNeverCallAdapter(string? query)
    {
        var adapter = new Catalogue();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => UseCases(adapter).SearchAsync(Learner, query, 20, default));
        Assert.Equal((400, "dictionary.invalid_query"), (ex.Status, ex.Code));
        Assert.Equal(0, adapter.Calls);
    }

    [Fact]
    public void NormalizesCaseWhitespaceAndUnicode()
    {
        Assert.Equal("mivora café", DictionaryQuery.Normalize("  MIVORA   CAFE\u0301  "));
        Assert.Equal(200, DictionaryQuery.Normalize(new string('a', 200)).Length);
        Assert.Throws<UseCaseException>(() => DictionaryQuery.Normalize(new string('a', 201)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public async Task InvalidBoundsNeverCallAdapter(int limit)
    {
        var adapter = new Catalogue();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => UseCases(adapter).SearchAsync(Learner, "mi", limit, default));
        Assert.Equal("dictionary.invalid_limit", ex.Code);
        Assert.Equal(0, adapter.Calls);
    }

    [Fact]
    public async Task MultipleSensesRemainDistinctAndResultsAreBounded()
    {
        var first = Sense("1");
        var second = Sense("2");
        var adapter = new Catalogue { Rows = [first, second, Sense("3")] };
        var result = await UseCases(adapter).SearchAsync(Learner, " MI ", 2, default);
        Assert.Equal(("en", "mi", 3), adapter.Request);
        Assert.Equal(new[] { first.EntryId, second.EntryId }, result.Items.Select(x => x.Id));
        Assert.True(result.HasMore);
        var detail = await UseCases(adapter).DetailAsync(Learner, first.EntryId, default);
        Assert.Equal(Learner.Id, result.AccountId);
        Assert.Equal(first.EntryId, detail.Id);
        Assert.Equal(first.Meaning, detail.Meaning);
        Assert.Equal(first.Attribution, detail.Attribution);
        Assert.DoesNotContain("LicenseEvidence", System.Text.Json.JsonSerializer.Serialize(detail));
    }

    [Fact]
    public async Task NoResultAndMissingDetailAreDistinct()
    {
        var useCases = UseCases(new Catalogue());
        var result = await useCases.SearchAsync(Learner, "unknown", 50, default);
        Assert.Empty(result.Items);
        Assert.False(result.HasMore);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => useCases.DetailAsync(Learner, Guid.NewGuid(), default));
        Assert.Equal((404, "dictionary.not_found"), (ex.Status, ex.Code));
    }

    [Fact]
    public async Task MissingRightsFailsClosedAndAdapterFailureIs503()
    {
        var adapter = new Catalogue { Rows = [Sense("1") with { LicenseEvidence = "" }] };
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => UseCases(adapter).SearchAsync(Learner, "mi", 1, default));
        Assert.Equal((503, "dictionary.unavailable"), (ex.Status, ex.Code));
        adapter.Fail = true;
        ex = await Assert.ThrowsAsync<UseCaseException>(() => UseCases(adapter).SearchAsync(Learner, "mi", 1, default));
        Assert.Equal(503, ex.Status);
    }

    [Fact]
    public async Task AudioIsOptionalAndUnlicensedOrExternalAudioFallsBackToIpa()
    {
        var sense = Sense("1");
        var adapter = new Catalogue { Rows = [sense] };
        Assert.Null((await UseCases(adapter).DetailAsync(Learner, sense.EntryId, default)).AudioUrl);
        var audio = new DictionaryAudio("/api/v1/media/" + Guid.NewGuid(), "US", "Synthetic source", "Test author", "TEST-ONLY", "Synthetic");
        adapter.Rows = [sense with { Audio = audio }];
        var approved = await UseCases(adapter).DetailAsync(Learner, sense.EntryId, default);
        Assert.Equal(audio.Path, approved.AudioUrl);
        Assert.Equal(audio.Attribution, approved.AudioAttribution);
        Assert.Equal(audio.LicenseCode, approved.AudioLicenseCode);
        adapter.Rows = [sense with { Audio = audio with { Path = "https://example.invalid/audio" } }];
        var detail = await UseCases(adapter).DetailAsync(Learner, sense.EntryId, default);
        Assert.Null(detail.AudioUrl);
        Assert.Equal(sense.Ipa, detail.Ipa);
        Assert.Equal(sense.Attribution, detail.Attribution);
        adapter.Rows = [sense with { Audio = audio with { LicenseEvidence = "" } }];
        Assert.Null((await UseCases(adapter).DetailAsync(Learner, sense.EntryId, default)).AudioUrl);
    }

    [Fact]
    public async Task IneligibleAccountCannotReadCatalogue()
    {
        var adapter = new Catalogue();
        var useCases = UseCases(adapter, false);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => useCases.SearchAsync(Learner, "mi", 1, default));
        Assert.Equal(403, ex.Status);
        ex = await Assert.ThrowsAsync<UseCaseException>(() => useCases.DetailAsync(Learner, Guid.NewGuid(), default));
        Assert.Equal(403, ex.Status);
        Assert.Equal(0, adapter.Calls);
    }

    [Fact]
    public async Task AdapterOverReturningIsNotSilentlyAccepted()
    {
        var adapter = new Catalogue { Rows = [Sense("1"), Sense("2"), Sense("3")], IgnoreBound = true };
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => UseCases(adapter).SearchAsync(Learner, "mi", 1, default));
        Assert.Equal(503, ex.Status);
    }

    [Fact]
    public async Task IncompleteOnboardingCannotReadCatalogue()
    {
        var adapter = new Catalogue();
        var useCases = UseCases(adapter, completed: false);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => useCases.SearchAsync(Learner, "mi", 1, default));
        Assert.Equal((403, "profile.onboarding_required"), (ex.Status, ex.Code));
        Assert.Equal(0, adapter.Calls);
    }

    [Fact]
    public async Task DuplicateSenseIdAndMissingLookaheadRightsFailClosed()
    {
        var sense = Sense("1");
        var adapter = new Catalogue { Rows = [sense, sense] };
        var useCases = UseCases(adapter);
        var duplicate = await Assert.ThrowsAsync<UseCaseException>(() => useCases.SearchAsync(Learner, "mi", 1, default));
        Assert.Equal(503, duplicate.Status);
        adapter.Rows = [sense, Sense("2") with { Attribution = "" }];
        var unlicensed = await Assert.ThrowsAsync<UseCaseException>(() => useCases.SearchAsync(Learner, "mi", 1, default));
        Assert.Equal(503, unlicensed.Status);
    }

    private static DictionaryUseCases UseCases(Catalogue catalogue, bool eligible = true, bool completed = true) =>
        new(catalogue, new LearnerOnboarding(new Profiles(eligible, completed)));

    private sealed class Profiles(bool eligible, bool completed) : ILearningProfileRepository
    {
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(eligible);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(completed);
        public Task<LearningProfile?> FindAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public void Add(LearningProfile profile) => throw new NotSupportedException();
    }

    private sealed class Catalogue : IDictionaryCatalogue
    {
        public DictionarySense[] Rows { get; set; } = [];
        public bool Fail { get; set; }
        public bool IgnoreBound { get; set; }
        public int Calls { get; private set; }
        public (string, string, int) Request { get; private set; }
        public Task<IReadOnlyList<DictionarySense>> SearchAsync(string languageCode, string normalizedPrefix, int take, CancellationToken ct)
        {
            Calls++;
            Request = (languageCode, normalizedPrefix, take);
            if (Fail)
                throw new DictionaryUnavailableException();
            return Task.FromResult<IReadOnlyList<DictionarySense>>(IgnoreBound ? Rows : Rows.Take(take).ToArray());
        }
        public Task<DictionarySense?> FindAsync(Guid entryId, CancellationToken ct)
        {
            Calls++;
            if (Fail)
                throw new DictionaryUnavailableException();
            return Task.FromResult(Rows.SingleOrDefault(x => x.EntryId == entryId));
        }
    }
}
