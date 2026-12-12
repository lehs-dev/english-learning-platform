using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.UnitTests;

public sealed class EnrollmentUseCaseTests
{
    [Fact]
    public async Task EnrollMissingVersionReturns404()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).EnrollAsync(Learner(), Guid.NewGuid(), default));
        Assert.Equal(404, ex.Status);
        Assert.Equal("content.not_found", ex.Code);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task EnrollEmptyIdReturns404()
    {
        var store = new Store();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).EnrollAsync(Learner(), Guid.Empty, default));
        Assert.Equal(404, ex.Status);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task EnrollUnpublishedVersionReturns404()
    {
        var store = new Store();
        store.Course = CourseVersion.Create(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Travel", ProficiencyLevel.A1, Guid.NewGuid());
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).EnrollAsync(Learner(), store.Course.Id, default));
        Assert.Equal(404, ex.Status);
        Assert.Empty(store.Enrollments);
    }

    [Fact]
    public async Task EnrollCreatesActiveEnrollmentPinnedToVersion()
    {
        var store = new Store();
        store.Course = PublishedCourse();
        var actor = Learner();
        var dto = await Service(store).EnrollAsync(actor, store.Course.Id, default);
        Assert.Equal(store.Course.Id, dto.CourseVersionId);
        Assert.Equal(store.Course.CourseId, dto.CourseId);
        Assert.Equal("Travel", dto.Title);
        Assert.Equal("A1", dto.Level);
        Assert.Equal("Active", dto.Status);
        Assert.Single(store.Enrollments);
        Assert.Equal(1, store.Commits);
        Assert.Equal(actor.Id, store.Enrollments[0].UserId);
    }

    [Fact]
    public async Task EnrollPaidVersionRejectsFreeEnrollmentWithoutWriting()
    {
        var store = new Store { Course = PublishedCourse(149_000) };
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).EnrollAsync(Learner(), store.Course.Id, default));
        Assert.Equal((409, "learning.paid_enrollment_unavailable"), (ex.Status, ex.Code));
        Assert.Empty(store.Enrollments);
        Assert.Equal(0, store.Commits);
    }

    [Fact]
    public async Task TuitionDisabledEnrollsPublishedVersionWithHistoricalPrice()
    {
        var store = new Store { Course = PublishedCourse(149_000) };
        var service = Service(store, new CourseTuitionPolicy(Enabled: false));
        var actor = Learner();

        var enrolled = await service.EnrollAsync(actor, store.Course.Id, default);

        Assert.Equal(store.Course.Id, enrolled.CourseVersionId);
        Assert.Equal(enrolled, await service.EnrollAsync(actor, store.Course.Id, default));
        Assert.Equal(0, (await service.OutlineAsync(actor, store.Course.Id, default)).PriceVnd);
        Assert.Equal(149_000, store.Course.PriceVnd);
        Assert.Single(store.Enrollments);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task EnrollTwiceReturnsSameEnrollmentWithoutSecondCommit()
    {
        var store = new Store();
        store.Course = PublishedCourse();
        var service = Service(store);
        var actor = Learner();
        var first = await service.EnrollAsync(actor, store.Course.Id, default);
        var second = await service.EnrollAsync(actor, store.Course.Id, default);
        Assert.Equal(first.Id, second.Id);
        Assert.Single(store.Enrollments);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task EnrollRejectsStaleAccountWithoutWritingAndLookupRemainsScopedAfterSupersession()
    {
        var course = PublishedCourse();
        var store = new Store { Course = course };
        var service = Service(store);
        var owner = Learner();
        var other = Learner();

        var failure = await Assert.ThrowsAsync<UseCaseException>(() => service.EnrollAsync(other, course.Id, default, owner.Id));
        Assert.Equal((409, "learning.account_changed"), (failure.Status, failure.Code));
        Assert.Equal(0, store.Commits);
        var enrolled = await service.EnrollAsync(owner, course.Id, default, owner.Id);
        store.Active = false;

        Assert.Equal(new EnrollmentView(owner.Id, enrolled), await service.GetForVersionAsync(owner, course.Id, default));
        Assert.Equal(new EnrollmentView(other.Id, null), await service.GetForVersionAsync(other, course.Id, default));
        Assert.Equal(new EnrollmentView(owner.Id, null), await service.GetForVersionAsync(owner, Guid.NewGuid(), default));
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task SupersededVersionReplaysForOwnerAndRejectsNewEnrollment()
    {
        var store = new Store { Course = PublishedCourse() };
        var service = Service(store);
        var owner = Learner();
        var earlier = await service.EnrollAsync(owner, store.Course.Id, default);
        store.Active = false;
        Assert.Equal(earlier, await service.EnrollAsync(owner, store.Course.Id, default));
        var denied = await Assert.ThrowsAsync<UseCaseException>(() =>
            service.EnrollAsync(Learner(), store.Course.Id, default));
        Assert.Equal(404, denied.Status);
        Assert.Equal(1, store.Commits);
    }

    [Fact]
    public async Task ReplacementKeepsExistingLearnerPinnedAndAllowsNewLearnerToEnroll()
    {
        var original = PublishedCourse();
        var store = new Store { Course = original };
        var service = Service(store);
        var owner = Learner();
        var enrollment = await service.EnrollAsync(owner, original.Id, default);
        store.PreviousCourse = original;
        var replacement = PublishedCourse(courseId: original.CourseId);
        store.Course = replacement;

        Assert.Equal(enrollment, await service.EnrollAsync(owner, replacement.Id, default));
        var view = await service.GetForVersionAsync(owner, replacement.Id, default, includePinned: true);
        Assert.Null(view.Enrollment);
        Assert.Equal(enrollment, view.PinnedEnrollment);
        Assert.Equal(1, store.Commits);
        Assert.Equal(replacement.Id, (await service.EnrollAsync(Learner(), replacement.Id, default)).CourseVersionId);
        Assert.Equal(2, store.Commits);
    }

    [Fact]
    public async Task ListReturnsEnrollments()
    {
        var store = new Store();
        var expected = new[]
        {
            new EnrollmentDto(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Travel", "A1", "Active", DateTimeOffset.UnixEpoch),
        };
        store.Listed = expected;
        var result = await Service(store).ListAsync(Learner(), default);
        Assert.Same(expected, result);
    }

    [Fact]
    public async Task EnrollCommitConflictReturnsWinnerEnrollment()
    {
        var store = new Store();
        store.Course = PublishedCourse();
        var actor = Learner();
        var winner = Enrollment.Create(Guid.NewGuid(), actor.Id, store.Course.Id, Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        store.Enrollments.Add(winner);
        store.CommitFailure = new UseCaseException(409, "learning.enrollment_exists", "Already enrolled.");
        var dto = await Service(store).EnrollAsync(actor, store.Course.Id, default);
        Assert.Equal(winner.Id, dto.Id);
        Assert.Equal(1, store.Commits);
        Assert.Single(store.Enrollments);
    }

    [Fact]
    public async Task EnrollOtherCommitConflictPropagates()
    {
        var store = new Store();
        store.Course = PublishedCourse();
        store.CommitFailure = new UseCaseException(409, "content.concurrent_update", "Refresh the course and retry.");
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            Service(store).EnrollAsync(Learner(), store.Course.Id, default));
        Assert.Equal("content.concurrent_update", ex.Code);
    }

    [Fact]
    public async Task Incomplete_onboarding_blocks_enroll_and_list()
    {
        var store = new Store { HasProfile = false };
        var service = Service(store);
        var ex = await Assert.ThrowsAsync<UseCaseException>(() => service.EnrollAsync(Learner(), Guid.NewGuid(), default));
        Assert.Equal("profile.onboarding_required", ex.Code);
        await Assert.ThrowsAsync<UseCaseException>(() => service.ListAsync(Learner(), default));
        Assert.Equal(0, store.Commits);
    }

    private static Actor Learner() => new(Guid.NewGuid(), new HashSet<string>());

    private static CourseVersion PublishedCourse(int priceVnd = 0, Guid? courseId = null)
    {
        var course = CourseVersion.Create(courseId ?? Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Travel", ProficiencyLevel.A1,
            Guid.NewGuid(), priceVnd: priceVnd);
        course.AddLesson(Guid.NewGuid(), "Hello", "Say hello", Guid.NewGuid(), null, Guid.NewGuid(), Guid.NewGuid());
        course.SubmitForReview(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        course.Approve(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.UnixEpoch);
        course.Publish(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid());
        return course;
    }

    private static EnrollmentUseCases Service(Store store, CourseTuitionPolicy? tuition = null) =>
        new(store, store, store, store, TimeProvider.System, new LearnerOnboarding(store), store, new CourseVersionAccess(store), tuition);

    private sealed class Store : IEnrollmentRepository, IEnrollmentQueries, ICourseRepository, IUnitOfWork, ILearningProfileRepository, ICoursePublications, ICourseVersionAccess
    {
        public Task<bool> IsBlockedAsync(Guid courseVersionId, CancellationToken ct) => Task.FromResult(false);
        public bool HasProfile { get; set; } = true;
        Task<LearningProfile?> ILearningProfileRepository.FindAsync(Guid userId, CancellationToken ct) => Task.FromResult<LearningProfile?>(null);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(HasProfile);
        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(true);
        public void Add(LearningProfile profile) => throw new NotSupportedException();

        public CourseVersion? Course { get; set; }
        public CourseVersion? PreviousCourse { get; set; }
        public List<Enrollment> Enrollments { get; } = [];
        public IReadOnlyList<EnrollmentDto> Listed { get; set; } = [];
        public UseCaseException? CommitFailure { get; set; }
        public bool Active { get; set; } = true;
        public int Commits { get; private set; }
        private readonly List<Enrollment> _pending = [];

        public void Add(CourseVersion version) => Course = version;
        public Task<Guid?> FindLinkedAccountAsync(Guid userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<CourseVersion?> FindAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Course?.Id == id ? Course : null);
        public Task<int?> FindLatestOwnedVersionNumberAsync(Guid courseId, Guid authorId, CancellationToken ct) => throw new NotSupportedException();
        public Task CommitAsync(CancellationToken ct)
        {
            Commits++;
            if (CommitFailure is not null)
            {
                // A failed commit persists nothing, like a rolled-back transaction.
                _pending.Clear();
                throw CommitFailure;
            }
            Enrollments.AddRange(_pending);
            _pending.Clear();
            return Task.CompletedTask;
        }

        public Task CommitReorderAsync(Guid courseId, CancellationToken ct)
        {
            Commits++;
            return Task.CompletedTask;
        }

        Task<Enrollment?> IEnrollmentRepository.FindAsync(Guid userId, Guid courseVersionId, CancellationToken ct) =>
            Task.FromResult(CommitFailure?.Code == "learning.enrollment_exists" && Commits == 0
                ? null
                : Enrollments.SingleOrDefault(e => e.UserId == userId && e.CourseVersionId == courseVersionId));
        Task<Enrollment?> IEnrollmentRepository.FindByIdAsync(Guid enrollmentId, CancellationToken ct) =>
            Task.FromResult(Enrollments.SingleOrDefault(e => e.Id == enrollmentId));
        public void Add(Enrollment enrollment) => _pending.Add(enrollment);
        public Task<IReadOnlyList<EnrollmentDto>> ListAsync(Guid userId, CancellationToken ct) => Task.FromResult(Listed);
        public Task<EnrollmentDto?> GetForVersionAsync(Guid userId, Guid courseVersionId, CancellationToken ct)
        {
            var item = Enrollments.SingleOrDefault(row => row.UserId == userId && row.CourseVersionId == courseVersionId);
            var course = Version(courseVersionId);
            return Task.FromResult(item is null || course is null ? null :
                new EnrollmentDto(item.Id, course.Id, course.CourseId, course.Title, course.Level.ToString(), item.Status.ToString(), item.EnrolledAt));
        }
        public Task<EnrollmentDto?> GetForCourseAsync(Guid userId, Guid courseId, CancellationToken ct)
        {
            var match = Enrollments.FirstOrDefault(row => row.UserId == userId && Version(row.CourseVersionId)?.CourseId == courseId);
            return match is null || (CommitFailure?.Code == "learning.enrollment_exists" && Commits == 0)
                ? Task.FromResult<EnrollmentDto?>(null) : GetForVersionAsync(userId, match.CourseVersionId, ct);
        }
        public Task<CoursePreview?> GetOutlineAsync(Guid courseVersionId, CancellationToken ct)
        {
            var version = Version(courseVersionId);
            return Task.FromResult(version is not { Status: PublicationStatus.Published } ? null :
                new CoursePreview(version.Id, version.CourseId, version.Title, version.Level.ToString(),
                    version.PublishedAt, [], version.PriceVnd));
        }
        public Task<Guid?> FindCourseIdAsync(Guid versionId, CancellationToken ct) => Task.FromResult(Version(versionId)?.CourseId);
        private CourseVersion? Version(Guid id) => Course?.Id == id ? Course : PreviousCourse?.Id == id ? PreviousCourse : null;
        public Task<ActivePublication?> FindActiveAsync(Guid courseId, CancellationToken ct) =>
            Task.FromResult(Active && Course is { } version && version.CourseId == courseId && version.PublishedAt is { } at
                ? new ActivePublication(PublicationWindow.Open(Guid.NewGuid(), version, Guid.NewGuid(), at), version.Number)
                : null);
        public Task<T> InTransactionAsync<T>(Guid courseId, PublicationLock mode, Func<Task<T>> operation, CancellationToken ct)
        {
            Assert.Equal(PublicationLock.Shared, mode);
            return operation();
        }
        public void Add(PublicationWindow window) => throw new NotSupportedException();
    }
}
