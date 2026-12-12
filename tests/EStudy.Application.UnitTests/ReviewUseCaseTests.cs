using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Retention;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;

namespace EStudy.Application.UnitTests;

public sealed class ReviewUseCaseTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 7, 0, 0, TimeSpan.Zero);
    private readonly Actor actor = new(Guid.NewGuid(), new HashSet<string>());
    private readonly Store store = new();
    private ReviewUseCases Service => new(store, store, new LearnerOnboarding(store), new FixedClock());
    private ReviewTarget Add(Guid owner, DateTimeOffset due, int stage = 0) => store.Add(owner, due, stage);
    private static ReviewInput Input(ReviewTarget target, string rating = "Good", string key = "key-1") =>
        new(rating, key, target.Revision);

    [Fact]
    public async Task Review_returns_snapshot_and_replays_after_later_review()
    {
        var target = Add(actor.Id, Now);
        var first = await Service.ReviewAsync(actor, target.Id, Input(target), default);
        Assert.True(first.WasDue);
        Assert.True(first.DueXpEligible);
        Assert.Equal(0, first.PreviousStage);
        Assert.Equal(Now, first.PreviousDueAt);
        Assert.Equal(1, first.NextStage);
        Assert.Equal(Now.AddDays(3), first.NextDueAt);
        Assert.Equal("P-05/v1", first.PolicyVersion);
        var current = (await store.FindOwnedAsync(actor.Id, target.Id, default))!;
        var second = await Service.ReviewAsync(actor, target.Id, Input(current, "Easy", "key-2"), default);
        Assert.False(second.WasDue);
        Assert.False(second.DueXpEligible);
        Assert.Equal(3, second.NextStage);
        Assert.Equal(first, await Service.ReviewAsync(actor, target.Id, Input(target), default));
        Assert.Equal(2, store.LogCount);
        Assert.Equal(second.Revision, (await store.FindOwnedAsync(actor.Id, target.Id, default))!.Revision);
    }

    [Fact]
    public async Task Reused_key_with_changed_payload_and_stale_writer_are_conflicts()
    {
        var target = Add(actor.Id, Now);
        await Service.ReviewAsync(actor, target.Id, Input(target), default);
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service.ReviewAsync(actor, target.Id, Input(target, "Easy"), default));
        Assert.Equal("review.conflicting_request", error.Code);
        error = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service.ReviewAsync(actor, target.Id, Input(target, "Good", "other-key"), default));
        Assert.Equal("review.concurrent_update", error.Code);
        Assert.Equal(409, error.Status);
        Assert.Equal(1, store.LogCount);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("Good, Easy")]
    [InlineData("good")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Invalid_rating_does_not_write(string? rating)
    {
        var target = Add(actor.Id, Now);
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service.ReviewAsync(actor, target.Id, Input(target) with { Rating = rating }, default));
        Assert.Equal(400, error.Status);
        Assert.Equal("review.invalid_rating", error.Code);
        Assert.Equal(0, store.LogCount);
    }

    [Fact]
    public async Task Due_page_passes_server_cutoff_and_actor_and_excludes_other_learner()
    {
        var past = Add(actor.Id, Now.AddTicks(-1));
        var exact = Add(actor.Id, Now);
        Add(actor.Id, Now.AddTicks(1));
        Add(Guid.NewGuid(), Now.AddDays(-2));
        var first = await Service.DueAsync(actor, 1, 1, default);
        Assert.Equal(actor.Id, first.AccountId);
        Assert.Equal(2, first.Total);
        Assert.Equal(past.Id, Assert.Single(first.Items).Id);
        Assert.Equal(exact.Id, Assert.Single((await Service.DueAsync(actor, 2, 1, default)).Items).Id);
        Assert.Empty((await Service.DueAsync(actor, 3, 1, default)).Items);
        Assert.Equal(0, (await Service.DueAsync(new Actor(Guid.NewGuid(), new HashSet<string>()), 1, 20, default)).Total);
        await Service.ReviewAsync(actor, past.Id, Input(past), default);
        Assert.Equal(exact.Id, Assert.Single((await Service.DueAsync(actor, 1, 20, default)).Items).Id);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1001, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Invalid_page_rejected(int page, int size)
    {
        var error = await Assert.ThrowsAsync<UseCaseException>(() => Service.DueAsync(actor, page, size, default));
        Assert.Equal("review.invalid_page", error.Code);
    }

    [Fact]
    public async Task Foreign_item_is_not_found_and_ineligible_actor_denied()
    {
        var foreign = Add(Guid.NewGuid(), Now);
        var error = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service.ReviewAsync(actor, foreign.Id, Input(foreign), default));
        Assert.Equal(404, error.Status);
        store.Eligible = false;
        error = await Assert.ThrowsAsync<UseCaseException>(() => Service.DueAsync(actor, 1, 20, default));
        Assert.Equal(403, error.Status);
        Assert.Equal(0, store.LogCount);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Commit_conflict_reloads_winner_without_blind_retry(bool sameKey)
    {
        var target = Add(actor.Id, Now);
        store.BeforeCommit = async () =>
        {
            await Service.ReviewAsync(actor, target.Id,
            Input(target, "Good", sameKey ? "key-1" : "winner"), default);
        };
        if (sameKey)
        {
            var result = await Service.ReviewAsync(actor, target.Id, Input(target), default);
            Assert.Equal(store.Logs.Values.Single().Result, result);
        }
        else
        {
            var error = await Assert.ThrowsAsync<UseCaseException>(() =>
                Service.ReviewAsync(actor, target.Id, Input(target), default));
            Assert.Equal("review.concurrent_update", error.Code);
        }
        Assert.Equal(1, store.LogCount);
    }

    [Fact]
    public async Task Failed_commit_does_not_return_success()
    {
        var target = Add(actor.Id, Now);
        store.FailCommit = true;
        await Assert.ThrowsAsync<InvalidOperationException>(() => Service.ReviewAsync(actor, target.Id, Input(target), default));
        Assert.Equal(0, store.LogCount);
        Assert.Equal(target, await store.FindOwnedAsync(actor.Id, target.Id, default));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }

    // Orchestration fake only. It does not demonstrate SQL isolation, unique
    // constraints or real transactional rollback; those need provider tests.
    private sealed class Store : IReviewStore, IReviewQueries, ILearningProfileRepository
    {
        private readonly Dictionary<Guid, (Guid Owner, ReviewTarget Target)> targets = new();
        public Dictionary<(Guid, string), RecordedReview> Logs { get; } = new();
        public int LogCount => Logs.Count;
        public bool Eligible { get; set; } = true;
        public bool FailCommit { get; set; }
        public Func<Task>? BeforeCommit { get; set; }
        public ReviewTarget Add(Guid owner, DateTimeOffset due, int stage)
        {
            var target = new ReviewTarget(Guid.NewGuid(), Guid.NewGuid(), new ReviewSchedule(stage, due), false);
            targets.Add(target.Id, (owner, target));
            return target;
        }
        public Task<ReviewTarget?> FindOwnedAsync(Guid userId, Guid id, CancellationToken ct) =>
            Task.FromResult(targets.TryGetValue(id, out var row) && row.Owner == userId ? row.Target : null);
        public Task<RecordedReview?> FindRecordedAsync(Guid userId, Guid id, string requestKey, CancellationToken ct) =>
            Task.FromResult(targets.TryGetValue(id, out var row) && row.Owner == userId ? Logs.GetValueOrDefault((id, requestKey)) : null);
        public async Task<bool> TryCommitReviewAsync(Guid userId, Guid id, Guid expectedRevision, string requestKey,
            string payloadHash, ReviewResult result, CancellationToken ct)
        {
            var hook = BeforeCommit;
            BeforeCommit = null;
            if (hook is not null)
                await hook();
            if (FailCommit)
                throw new InvalidOperationException("Fixture commit failure.");
            var current = await FindOwnedAsync(userId, id, ct);
            if (current is null || current.Revision != expectedRevision || current.IsSuspended || Logs.ContainsKey((id, requestKey)))
                return false;
            targets[id] = (userId, current with
            {
                Revision = result.Revision,
                Schedule = new ReviewSchedule(result.NextStage, result.NextDueAt)
            });
            Logs.Add((id, requestKey), new RecordedReview(payloadHash, result));
            return true;
        }
        public Task<DueVocabularyPage> DueAsync(Guid userId, DateTimeOffset cutoff, int page, int pageSize, CancellationToken ct)
        {
            var rows = targets.Values.Where(x => x.Owner == userId && !x.Target.IsSuspended && x.Target.Schedule.IsDue(cutoff))
                .Select(x => x.Target).OrderBy(x => x.Schedule.DueAt).ThenBy(x => x.Id).ToArray();
            var items = rows.Skip((page - 1) * pageSize).Take(pageSize).Select(x =>
                new DueVocabularyItem(x.Id, x.Id, "term", "meaning", null, x.Schedule.Stage, x.Schedule.DueAt, x.Revision)).ToArray();
            return Task.FromResult(new DueVocabularyPage(userId, items, rows.Length, page, pageSize));
        }
        public Task<LearningProfile?> FindAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(true);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(Eligible);
        public void Add(LearningProfile profile) => throw new NotSupportedException();
    }
}
