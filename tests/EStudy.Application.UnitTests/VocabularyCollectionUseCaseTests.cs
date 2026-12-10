using System.Text.Json;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;

namespace EStudy.Application.UnitTests;

public sealed class VocabularyCollectionUseCaseTests
{
    private static readonly Actor Learner = new(Guid.NewGuid(), new HashSet<string>());

    [Fact]
    public async Task ListCombinesNormalizedFiltersAndUsesBoundedPage()
    {
        var store = new Store { ListedCollections = Enumerable.Repeat(Store.Collection, 51).ToArray() };
        var result = await Service(store).ListAsync(Learner, " a2 ", " Travel ", "  Rail travel  ", 2, default);

        Assert.Equal(new VocabularyCollectionFilter(ProficiencyLevel.A2, "travel", "Rail travel"), store.Filter);
        Assert.Equal(50, store.Skip);
        Assert.Equal(51, store.Take);
        Assert.Equal(Learner.Id, result.AccountId);
        Assert.Equal(50, result.Items.Count);
        Assert.True(result.HasMore);
    }

    [Fact]
    public async Task DetailNormalizesSlugAndReturnsOrderedGroupProjection()
    {
        var store = new Store();
        var result = await Service(store).DetailAsync(Learner, "RAIL-TRAVEL", default);

        Assert.Equal(Store.Collection.Slug, store.Slug);
        Assert.Equal(Store.Collection, result.Collection);
        Assert.Equal(Store.Groups, result.Groups);
        Assert.Equal(Learner.Id, result.AccountId);
    }

    [Fact]
    public async Task GroupUsesExactParentAndCanonicalSenseProjection()
    {
        var store = new Store();
        var service = Service(store);
        var active = await service.GroupAsync(Learner, "RAIL-TRAVEL", Store.Groups[0].Id, 3, default);
        Assert.Equal(Store.Collection.Slug, store.Slug);
        Assert.Equal(Store.Groups[0].Id, store.GroupId);
        Assert.Equal(100, store.Skip);
        Assert.Equal(51, store.Take);
        Assert.Equal(Learner.Id, active.AccountId);
        Assert.False(active.HasMore);
        Assert.Equal(Store.Sense, Assert.Single(active.Items));
        var payload = JsonSerializer.SerializeToElement(active.Items[0], JsonSerializerOptions.Web);
        Assert.False(payload.TryGetProperty("licenseEvidence", out _));
        Assert.False(payload.TryGetProperty("audioLicenseEvidence", out _));
        Assert.Equal("Fixture author", payload.GetProperty("attribution").GetString());

        var mismatched = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.GroupAsync(Learner, "another-collection", Store.Groups[0].Id, 1, default));
        Assert.Equal(404, mismatched.Status);
        Assert.Equal("retention.group_not_found", mismatched.Code);
        var empty = await service.GroupAsync(Learner, Store.Collection.Slug, Store.Groups[1].Id, 1, default);
        Assert.Empty(empty.Items);
        Assert.False(empty.HasMore);
    }

    [Theory]
    [InlineData("0", null, null, 1, "retention.invalid_level")]
    [InlineData("9", null, null, 1, "retention.invalid_level")]
    [InlineData("A1, A2", null, null, 1, "retention.invalid_level")]
    [InlineData(null, "travel,grammar", null, 1, "retention.invalid_topic")]
    [InlineData(null, null, "rail\ntravel", 1, "retention.invalid_search")]
    [InlineData(null, null, null, 0, "retention.invalid_page")]
    [InlineData(null, null, null, 10001, "retention.invalid_page")]
    public async Task InvalidListInputShortCircuitsBeforeQuery(string? level, string? topic, string? q, int page, string code)
    {
        var store = new Store();
        var failure = await Assert.ThrowsAsync<UseCaseException>(() => Service(store).ListAsync(Learner, level, topic, q, page, default));
        Assert.Equal(400, failure.Status);
        Assert.Equal(code, failure.Code);
        Assert.Equal(0, store.Reads);
    }

    [Fact]
    public async Task InvalidResourceIdentifiersDoNotQueryStorage()
    {
        var store = new Store();
        var service = Service(store);
        var collection = await Assert.ThrowsAsync<UseCaseException>(() => service.DetailAsync(Learner, "not/a/slug", default));
        var group = await Assert.ThrowsAsync<UseCaseException>(() => service.GroupAsync(Learner, Store.Collection.Slug, Guid.Empty, 1, default));
        Assert.Equal(404, collection.Status);
        Assert.Equal("retention.collection_not_found", collection.Code);
        Assert.Equal(404, group.Status);
        Assert.Equal("retention.group_not_found", group.Code);
        Assert.Equal(0, store.Reads);
    }

    [Theory]
    [InlineData(false, "profile.not_eligible")]
    [InlineData(true, "profile.onboarding_required")]
    public async Task EveryReadRequiresEligibleOnboardedLearner(bool eligible, string code)
    {
        var store = new Store { Eligible = eligible, HasProfile = false };
        var service = Service(store);
        Func<Task>[] reads =
        [
            () => service.ListAsync(Learner, null, null, null, 1, default),
            () => service.DetailAsync(Learner, Store.Collection.Slug, default),
            () => service.GroupAsync(Learner, Store.Collection.Slug, Store.Groups[0].Id, 1, default)
        ];
        foreach (var read in reads)
        {
            var failure = await Assert.ThrowsAsync<UseCaseException>(read);
            Assert.Equal(403, failure.Status);
            Assert.Equal(code, failure.Code);
        }
        Assert.Equal(0, store.Reads);
    }

    private static VocabularyCollectionUseCases Service(Store store) => new(store, new LearnerOnboarding(store));

    private sealed class Store : IVocabularyCollectionQueries, ILearningProfileRepository
    {
        public static VocabularyCollectionSummaryDto Collection { get; } = new(Guid.NewGuid(), "rail-travel", "Rail travel");
        public static IReadOnlyList<VocabularyGroupDto> Groups { get; } =
        [
            new(Guid.NewGuid(), "At the station", "A1", "travel", 1),
            new(Guid.NewGuid(), "Rail services", "A2", "travel", 2)
        ];
        public static VocabularyEntryDto Sense { get; } = VocabularyUseCases.ToDto(VocabularyEntry.Create(
            Guid.NewGuid(), "en", "noun-rail", "station", "a place where trains stop", "Fixture catalogue",
            "test-only", "Fixture author", "Internal fixture evidence", Guid.NewGuid()));
        public IReadOnlyList<VocabularyCollectionSummaryDto> ListedCollections { get; init; } = [];
        public bool Eligible { get; init; } = true;
        public bool HasProfile { get; init; } = true;
        public VocabularyCollectionFilter? Filter { get; private set; }
        public string? Slug { get; private set; }
        public Guid GroupId { get; private set; }
        public int Skip { get; private set; }
        public int Take { get; private set; }
        public int Reads { get; private set; }

        public Task<IReadOnlyList<VocabularyCollectionSummaryDto>> ListAsync(VocabularyCollectionFilter filter, int skip, int take,
            CancellationToken ct)
        {
            Reads++;
            Filter = filter;
            Skip = skip;
            Take = take;
            return Task.FromResult(ListedCollections);
        }

        public Task<VocabularyCollectionDetailDto?> DetailAsync(string slug, CancellationToken ct)
        {
            Reads++;
            Slug = slug;
            return Task.FromResult<VocabularyCollectionDetailDto?>(slug == Collection.Slug ? new(Collection, Groups) : null);
        }

        public Task<IReadOnlyList<VocabularyEntryDto>?> EntriesAsync(string slug, Guid groupId, int skip, int take, CancellationToken ct)
        {
            Reads++;
            Slug = slug;
            GroupId = groupId;
            Skip = skip;
            Take = take;
            if (slug != Collection.Slug || Groups.All(group => group.Id != groupId))
                return Task.FromResult<IReadOnlyList<VocabularyEntryDto>?>(null);
            return Task.FromResult<IReadOnlyList<VocabularyEntryDto>?>(groupId == Groups[0].Id ? [Sense] : []);
        }

        public Task<LearningProfile?> FindAsync(Guid userId, CancellationToken ct) => Task.FromResult<LearningProfile?>(null);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(HasProfile);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(Eligible);
        public void Add(LearningProfile profile) => throw new NotSupportedException();
    }
}
