using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Learning;

namespace EStudy.Application.UnitTests;

public sealed class ProgressUseCaseTests
{
    [Fact]
    public async Task Empty_account_returns_empty_page_with_account_identity()
    {
        var f = new Fixture();
        var result = await f.Service.EnrollmentsAsync(f.Other, 1, 20, default);
        Assert.Equal(f.Other.Id, result.AccountId);
        Assert.Empty(result.Items);
        Assert.False(result.HasMore);
    }

    [Fact]
    public async Task Versions_are_separate_and_page_bound_is_applied_before_return()
    {
        var f = new Fixture();
        var first = await f.Service.EnrollmentsAsync(f.Owner, 1, 1, default);
        var second = await f.Service.EnrollmentsAsync(f.Owner, 2, 1, default);
        Assert.True(first.HasMore);
        Assert.False(second.HasMore);
        Assert.Equal(f.V2, Assert.Single(first.Items).CourseVersionId);
        var old = Assert.Single(second.Items);
        Assert.Equal(f.V1, old.CourseVersionId);
        Assert.Equal(2, old.TotalLessons);
        Assert.Equal(1, old.CompletedLessons);
        Assert.Equal(0, old.PassedLessons);
        Assert.Equal(50m, old.CompletionPercent);
        Assert.Equal(2, f.LastTake);
        Assert.Equal(1, f.LastOffset);
    }

    [Fact]
    public async Task Completed_failed_and_unstarted_lessons_are_distinct()
    {
        var f = new Fixture();
        var result = await f.Service.LessonsAsync(f.Owner, f.E1, 1, 20, default);
        Assert.Collection(result.Items,
            lesson =>
            {
                Assert.True(lesson.IsCompleted);
                Assert.False(lesson.HasPassed);
                Assert.Equal(60m, lesson.BestScore);
            },
            lesson =>
            {
                Assert.False(lesson.IsCompleted);
                Assert.False(lesson.HasPassed);
                Assert.Null(lesson.BestScore);
            });
    }

    [Fact]
    public async Task Committed_history_is_paged_and_keeps_failed_and_unscored_results()
    {
        var f = new Fixture();
        var first = await f.Service.ActivityAsync(f.Owner, f.E1, 1, 1, default);
        var second = await f.Service.ActivityAsync(f.Owner, f.E1, 2, 1, default);
        var unscored = Assert.Single(first.Items);
        var failed = Assert.Single(second.Items);
        Assert.Null(unscored.ScorePercent);
        Assert.Null(unscored.Passed);
        Assert.Equal(60m, failed.ScorePercent);
        Assert.Equal(false, failed.Passed);
        Assert.Equal(f.V1, failed.CourseVersionId);
        Assert.True(first.HasMore);
        Assert.False(second.HasMore);
        Assert.NotEqual(unscored.SessionId, failed.SessionId);
    }

    [Fact]
    public async Task Empty_history_for_owned_enrollment_is_not_a_missing_enrollment()
    {
        var f = new Fixture();
        var result = await f.Service.ActivityAsync(f.Owner, f.E2, 1, 20, default);
        Assert.Empty(result.Items);
        Assert.False(result.HasMore);
    }

    [Fact]
    public async Task Foreign_and_unknown_enrollment_have_same_error()
    {
        var f = new Fixture();
        var foreign = await Assert.ThrowsAsync<UseCaseException>(() =>
            f.Service.ActivityAsync(f.Other, f.E1, 1, 20, default));
        var missing = await Assert.ThrowsAsync<UseCaseException>(() =>
            f.Service.LessonsAsync(f.Owner, Guid.NewGuid(), 1, 20, default));
        Assert.Equal(404, foreign.Status);
        Assert.Equal(foreign.Code, missing.Code);
        Assert.Equal(foreign.Message, missing.Message);
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1001, 20)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    [InlineData(int.MaxValue, int.MaxValue)]
    public async Task Invalid_page_never_queries(int page, int pageSize)
    {
        var f = new Fixture();
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            f.Service.EnrollmentsAsync(f.Owner, page, pageSize, default));
        Assert.Equal(400, ex.Status);
        Assert.Equal(0, f.LastTake);
    }

    [Fact]
    public async Task Ineligible_account_is_denied_before_query()
    {
        var f = new Fixture { Eligible = false };
        var ex = await Assert.ThrowsAsync<UseCaseException>(() =>
            f.Service.EnrollmentsAsync(f.Owner, 1, 20, default));
        Assert.Equal(403, ex.Status);
        Assert.Equal(0, f.LastTake);
    }

    // Synthetic committed DTO fixture, not a SQL adapter or a UC-08 replay test.
    // It models two pinned versions, two lessons and two distinct completions.
    private sealed class Fixture : IProgressQueries, ILearningProfileRepository
    {
        private readonly Guid _course = Guid.NewGuid();
        private readonly Guid _lesson = Guid.NewGuid();
        private readonly Guid _otherLesson = Guid.NewGuid();
        private readonly Guid _newVersionLesson = Guid.NewGuid();
        private readonly Guid _failedSession = Guid.NewGuid();
        private readonly Guid _unscoredSession = Guid.NewGuid();
        private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

        public Actor Owner { get; } = new(Guid.NewGuid(), new HashSet<string>());
        public Actor Other { get; } = new(Guid.NewGuid(), new HashSet<string>());
        public Guid E1 { get; } = Guid.NewGuid();
        public Guid E2 { get; } = Guid.NewGuid();
        public Guid V1 { get; } = Guid.NewGuid();
        public Guid V2 { get; } = Guid.NewGuid();
        public bool Eligible { get; set; } = true;
        public int LastTake { get; private set; }
        public int LastOffset { get; private set; }
        public ProgressUseCases Service => new(this, new LearnerOnboarding(this));

        public Task<IReadOnlyList<ProgressEnrollmentDto>> EnrollmentsAsync(Guid userId, int offset, int take, CancellationToken ct)
        {
            ProgressEnrollmentDto[] rows = userId == Owner.Id
                ? [new(E1, _course, V1, 1, "Travel", 2, 1, 0, 50m, At),
                   new(E2, _course, V2, 2, "Travel revised", 1, 0, 0, 0m, At.AddDays(1))]
                : [];
            return Task.FromResult(Page(rows.OrderByDescending(x => x.EnrolledAt).ThenBy(x => x.EnrollmentId), offset, take, ct));
        }

        public Task<IReadOnlyList<ProgressLessonDto>?> LessonsAsync(Guid userId, Guid enrollmentId, int offset, int take, CancellationToken ct)
        {
            if (!Owns(userId, enrollmentId))
                return Task.FromResult<IReadOnlyList<ProgressLessonDto>?>(null);
            ProgressLessonDto[] rows = enrollmentId == E1
                ? [new(_otherLesson, "Second", 1, 2, false, false, null, null, null),
                   new(_lesson, "First", 1, 1, true, false, 60m, _unscoredSession, At)]
                : [new(_newVersionLesson, "First revised", 1, 1, false, false, null, null, null)];
            return Task.FromResult<IReadOnlyList<ProgressLessonDto>?>(Page(rows.OrderBy(x => x.SectionPosition).ThenBy(x => x.LessonPosition).ThenBy(x => x.LessonId), offset, take, ct));
        }

        public Task<CourseProgressSummary?> CourseSummaryAsync(Guid userId, Guid enrollmentId, CancellationToken ct) =>
            Task.FromResult<CourseProgressSummary?>(!Owns(userId, enrollmentId) ? null :
                enrollmentId == E1 ? new(2, 1, 0, null) : new(1, 0, 0, null));

        public Task<IReadOnlyList<ProgressActivityDto>?> ActivityAsync(Guid userId, Guid enrollmentId, int offset, int take, CancellationToken ct)
        {
            if (!Owns(userId, enrollmentId))
                return Task.FromResult<IReadOnlyList<ProgressActivityDto>?>(null);
            ProgressActivityDto[] rows = enrollmentId == E1
                ? [new(_failedSession, V1, _lesson, "First", "Study", 6m, 10m, 60m, false, 80m, At),
                   new(_unscoredSession, V1, _lesson, "First", "Practice", 0m, 0m, null, null, 80m, At.AddHours(1))]
                : [];
            return Task.FromResult<IReadOnlyList<ProgressActivityDto>?>(Page(rows.OrderByDescending(x => x.CompletedAt).ThenBy(x => x.SessionId), offset, take, ct));
        }

        private bool Owns(Guid userId, Guid enrollmentId) => userId == Owner.Id && (enrollmentId == E1 || enrollmentId == E2);

        private IReadOnlyList<T> Page<T>(IEnumerable<T> rows, int offset, int take, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            LastOffset = offset;
            LastTake = take;
            return rows.Skip(offset).Take(take).ToArray();
        }

        public Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct) => Task.FromResult(Eligible);
        public Task<bool> ExistsAsync(Guid userId, CancellationToken ct) => Task.FromResult(true);
        public Task<LearningProfile?> FindAsync(Guid userId, CancellationToken ct) => Task.FromResult<LearningProfile?>(null);
        public void Add(LearningProfile profile) => throw new NotSupportedException();
    }
}
