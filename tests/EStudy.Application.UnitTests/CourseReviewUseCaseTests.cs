using EStudy.Application.Common;
using EStudy.Application.Governance;
using EStudy.Application.Identity;
using EStudy.Domain.Governance;
using EStudy.Domain.Learning;

namespace EStudy.Application.UnitTests;

public sealed class CourseReviewUseCaseTests
{
    [Fact]
    public async Task GuestAndNonLearnerCannotProbeCourse()
    {
        var store = new Store { IsLearner = false };
        var guest = await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.UpsertAsync(null, Guid.Empty, store.V1, 5, null, null, default));
        Assert.Equal(401, guest.Status);
        var denied = await Assert.ThrowsAsync<UseCaseException>(() => store.Save(store.V1, 5));
        Assert.Equal(403, denied.Status);
        Assert.Equal(0, store.VisibilityCalls);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task HiddenAndWrongVersionAre404WithoutReviewLookup()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => store.Save(Guid.NewGuid(), 5));
        Assert.Equal(404, ex.Status);
        Assert.Equal(0, store.ReviewLookups);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task NoEligibleEnrollmentDeniesWithoutReviewLookup()
    {
        var store = new Store { Eligible = false };
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => store.Save(store.V1, 5));
        Assert.Equal("reviews.enrollment_required", ex.Code);
        Assert.Equal(0, store.ReviewLookups);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task ReviewThroughNewVersionChangesSameLogicalReviewAndReplayIsNoOp()
    {
        var store = new Store();
        var first = await store.Save(store.V1, 3, " First ");
        var changed = await store.Save(store.V2, 5, " New ", first.Revision);
        var replay = await store.Save(store.V2, 5, "New", first.Revision);
        Assert.Equal(first.Id, changed.Id);
        Assert.Equal(store.Course, changed.CourseId);
        Assert.Equal(changed, replay);
        Assert.Equal(2, store.Commits);
        Assert.Single(store.Reviews);
        Assert.Equal(store.Actor.Id, store.Reviews[0].UserId);
        Assert.Equal(store.Course, store.Reviews[0].CourseId);
    }

    [Fact]
    public async Task StaleDifferentPayloadCannotOverwriteNewerReview()
    {
        var store = new Store();
        var first = await store.Save(store.V1, 3);
        var changed = await store.Save(store.V2, 4, revision: first.Revision);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => store.Save(store.V1, 1, revision: first.Revision));
        Assert.Equal(409, ex.Status);
        Assert.Equal(changed.Revision, store.Reviews[0].Revision);
        Assert.Equal(4, store.Reviews[0].Rating);
        Assert.Equal(2, store.Commits);
    }

    [Fact]
    public async Task InvalidRatingAndChangedAccountAreRejectedWithoutCommit()
    {
        var store = new Store();
        Assert.Equal(400, (await Assert.ThrowsAsync<UseCaseException>(() => store.Save(store.V1, 6))).Status);
        Assert.Equal(409, (await Assert.ThrowsAsync<UseCaseException>(() =>
            store.Service.UpsertAsync(store.Actor, Guid.NewGuid(), store.V1, 5, null, null, default))).Status);
        Assert.Empty(store.Reviews);
        Assert.Equal(0, store.Commits);
    }

    private sealed class Store : ICourseReviewRepository, ICourseReviewEligibility, ILearningProfileRepository, IUnitOfWork
    {
        public Actor Actor { get; } = new(Guid.NewGuid(), new HashSet<string>());
        public Guid Course { get; } = Guid.NewGuid();
        public Guid V1 { get; } = Guid.NewGuid();
        public Guid V2 { get; } = Guid.NewGuid();
        public bool Eligible { get; set; } = true;
        public bool IsLearner { get; set; } = true;
        public int VisibilityCalls { get; private set; }
        public int ReviewLookups { get; private set; }
        public int Commits { get; private set; }
        public List<CourseReview> Reviews { get; } = [];
        public CourseReviewUseCases Service => new(this, this, new LearnerOnboarding(this), this, TimeProvider.System);
        public Task<OwnCourseReviewDto> Save(Guid version, int rating, string? body = null, Guid? revision = null) =>
            Service.UpsertAsync(Actor, Actor.Id, version, rating, body, revision, default);
        public Task<Guid?> ResolveVisibleCourseAsync(Guid versionId, CancellationToken ct)
        {
            VisibilityCalls++;
            return Task.FromResult<Guid?>(versionId == V1 || versionId == V2 ? Course : null);
        }
        public Task<bool> HasActiveOrCompletedEnrollmentAsync(Guid userId, Guid courseId, CancellationToken ct) =>
            Task.FromResult(Eligible && userId == Actor.Id && courseId == Course);
        public Task<CourseReview?> FindAsync(Guid userId, Guid courseId, CancellationToken ct)
        {
            ReviewLookups++;
            return Task.FromResult(Reviews.SingleOrDefault(r => r.UserId == userId && r.CourseId == courseId));
        }
        public void Add(CourseReview review) => Reviews.Add(review);
        Task<LearningProfile?> ILearningProfileRepository.FindAsync(Guid userId, CancellationToken ct) => Task.FromResult<LearningProfile?>(null);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(IsLearner && userId == Actor.Id);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(true);
        public void Add(LearningProfile profile) => throw new NotSupportedException();
        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            return Task.CompletedTask;
        }
        public Task CommitReorderAsync(Guid courseId, CancellationToken ct) => throw new NotSupportedException();
    }
}
