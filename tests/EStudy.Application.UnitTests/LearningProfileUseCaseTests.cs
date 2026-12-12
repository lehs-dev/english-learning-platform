using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;

namespace EStudy.Application.UnitTests;

public sealed class LearningProfileUseCaseTests
{
    private readonly Store store = new();
    private readonly Actor actor = new(Guid.NewGuid(), new HashSet<string>());
    private LearningProfileUseCases Service => new(store, new LearnerOnboarding(store), store, store, TimeProvider.System, store);
    private LearningProfileInput Input => new(actor.Id, "B1", "Travel", null, 15, "UTC", "ShowName", null, null);

    [Fact]
    public async Task Create_read_update_and_reject_stale_revision()
    {
        Assert.Null((await Service.GetAsync(actor, default)).Profile);
        var created = (await Service.SaveAsync(actor, Input, default)).Profile!;
        var updated = (await Service.SaveAsync(actor, Input with { Revision = created.Revision, Goal = "Work" }, default)).Profile!;
        Assert.Equal("Work", updated.Goal);
        Assert.NotEqual(created.Revision, updated.Revision);
        var error = await Assert.ThrowsAsync<UseCaseException>(() => Service.SaveAsync(actor, Input with { Revision = created.Revision }, default));
        Assert.Equal(409, error.Status);
        Assert.Equal(2, store.Commits);
    }

    [Fact]
    public async Task Changed_account_and_ineligible_cannot_write()
    {
        var error = await Assert.ThrowsAsync<UseCaseException>(() => Service.SaveAsync(actor, Input with { ExpectedAccountId = Guid.NewGuid() }, default));
        Assert.Equal("profile.account_changed", error.Code);
        store.Eligible = false;
        error = await Assert.ThrowsAsync<UseCaseException>(() => Service.SaveAsync(actor, Input, default));
        Assert.Equal(403, error.Status);
        Assert.Equal(0, store.Commits);
    }

    [Theory]
    [InlineData("1", "UTC")]
    [InlineData("A1", "Pacific Standard Time")]
    [InlineData("A1", "Fake/Zone")]
    public async Task Invalid_level_or_timezone_rejected(string level, string zone)
    {
        var error = await Assert.ThrowsAsync<UseCaseException>(() => Service.SaveAsync(actor, Input with { Level = level, TimeZoneId = zone }, default));
        Assert.Equal(400, error.Status);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task Options_require_eligible_actor_but_not_completed_profile()
    {
        var options = await Service.OptionsAsync(actor, default);
        Assert.Contains("UTC", options.TimeZones);
        Assert.Contains("A1", options.Levels);
        Assert.False(options.PlacementTestAvailable);
        Assert.Equal(0, store.Commits);
        store.Eligible = false;
        var error = await Assert.ThrowsAsync<UseCaseException>(() => Service.OptionsAsync(actor, default));
        Assert.Equal(403, error.Status);
        Assert.Equal("profile.not_eligible", error.Code);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task Gate_requires_saved_profile()
    {
        var gate = new LearnerOnboarding(store);
        var error = await Assert.ThrowsAsync<UseCaseException>(() => gate.RequireCompletedAsync(actor, default));
        Assert.Equal("profile.onboarding_required", error.Code);
        await Service.SaveAsync(actor, Input, default);
        await gate.RequireCompletedAsync(actor, default);
    }

    private sealed class Store : ILearningProfileRepository, ITimeZoneCatalogue, IUnitOfWork, IStudyPreferenceCommit
    {
        private LearningProfile? profile;
        public int Commits { get; private set; }
        public bool Eligible { get; set; } = true;
        public IReadOnlyList<string> Ids => ["UTC"];
        public bool IsValid(string? id) => id == "UTC";
        public Task<LearningProfile?> FindAsync(Guid userId, CancellationToken ct) => Task.FromResult(profile?.UserId == userId ? profile : null);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(profile?.UserId == userId);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(Eligible);
        public void Add(LearningProfile value) => profile = value;
        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            return Task.CompletedTask;
        }
        Task IStudyPreferenceCommit.CommitAsync(Guid learnerId, DateTimeOffset changedAt, CancellationToken ct) => CommitAsync(ct);
        public Task CommitReorderAsync(Guid courseId, CancellationToken ct) => throw new NotSupportedException();
    }
}
