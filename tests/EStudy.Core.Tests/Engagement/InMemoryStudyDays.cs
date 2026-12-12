using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;

namespace EStudy.Core.Tests.Engagement;

internal sealed class InMemoryStudyDays
    : IStudyDayPersistence,
        IStudyDayTransactions
{
    internal static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );
    internal readonly Guid LearnerId = Guid.Parse(
        "e968e858-b71e-45ef-b732-a37a2d94d9fe"
    );
    internal StudyDayAccount? Account = new(
        true,
        true,
        null,
        true,
        false,
        "Active",
        "Learner"
    );
    internal Enrollment? Enrollment;
    internal bool Blocked;
    internal bool ExternalTransaction;
    internal Exception? AcquireError;
    internal Exception? SaveError;
    internal StudyDayPreferences Preferences = new("UTC", 5);
    internal readonly List<string> Events = [];
    internal readonly List<StudyDay> Staged = [];
    internal readonly List<StudyDay> Persisted = [];
    internal readonly List<SessionStudyObservation> Observations = [];
    internal readonly List<(
        Guid LearnerId,
        XpGrant Grant,
        Guid SourceId,
        DateTimeOffset At
    )> Grants = [];
    internal readonly List<TestApplicationTransaction> Transactions = [];
    internal int Saves;
    private bool active;
    internal StudyDayService Service => new(this, this);

    internal Session CreateSession(DateTimeOffset? at = null)
    {
        var now = at ?? Now;
        Enrollment = EStudy.Domain.Learning.Enrollment.Create(
            Guid.NewGuid(),
            LearnerId,
            Guid.NewGuid(),
            Guid.NewGuid(),
            now
        );
        return Session.Create(
            Guid.NewGuid(),
            Enrollment.Id,
            Enrollment.CourseVersionId,
            Guid.NewGuid(),
            SessionMode.Study,
            "Lesson",
            "Instruction",
            "request",
            "hash",
            80,
            Guid.NewGuid(),
            now
        );
    }

    public bool HasTransaction => active || ExternalTransaction;

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct) =>
        Begin("transaction");

    public Task<IApplicationTransaction> BeginSharedGovernanceAsync(
        CancellationToken ct
    ) => Begin("security:shared");

    private Task<IApplicationTransaction> Begin(string kind)
    {
        if (HasTransaction)
            throw new InvalidOperationException(
                "An outer transaction is already present."
            );
        Events.Add(kind);
        active = true;
        var beforeStaged = Staged.Select(Copy).ToArray();
        var beforePersisted = Persisted.Select(Copy).ToArray();
        var beforeGrants = Grants.Count;
        var beforeObservations = Observations.Count;
        var transaction = new TestApplicationTransaction(
            () =>
            {
                Events.Add("commit");
                active = false;
            },
            () =>
            {
                Events.Add("rollback");
                active = false;
                Staged.Clear();
                Staged.AddRange(beforeStaged);
                Persisted.Clear();
                Persisted.AddRange(beforePersisted);
                Grants.RemoveRange(beforeGrants, Grants.Count - beforeGrants);
                Observations.RemoveRange(
                    beforeObservations,
                    Observations.Count - beforeObservations
                );
            }
        );
        Transactions.Add(transaction);
        return Task.FromResult<IApplicationTransaction>(transaction);
    }

    public Task AcquireAsync(Guid learnerId, CancellationToken ct)
    {
        Events.Add("study-day-lock");
        return AcquireError is { } error
            ? Task.FromException(error)
            : Task.CompletedTask;
    }

    public Task<StudyDayAccount?> ReadAccountAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        Events.Add("account");
        return Task.FromResult(Account);
    }

    public Task<Enrollment?> ReadEnrollmentAsync(
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        Events.Add("enrollment");
        return Task.FromResult(
            Enrollment?.Id == enrollmentId ? Enrollment : null
        );
    }

    public Task<bool> IsVersionBlockedAsync(
        Guid versionId,
        CancellationToken ct
    )
    {
        Events.Add("blocked");
        return Task.FromResult(Blocked);
    }

    public StudyDay? FindStagedDay(Guid learnerId, DateTimeOffset at) =>
        Staged.SingleOrDefault(day =>
            day.LearnerId == learnerId && day.Window.Contains(at)
        );

    public StudyDay? FindStagedPrevious(Guid learnerId, DateTimeOffset at) =>
        Staged
            .Where(day => day.LearnerId == learnerId && day.EndUtc <= at)
            .MaxBy(day => day.EndUtc);

    public Task<StudyDay?> FindDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        Events.Add("day:find");
        var day = Persisted.SingleOrDefault(day =>
            day.LearnerId == learnerId && day.Window.Contains(at)
        );
        if (day is not null && Staged.All(staged => staged.Id != day.Id))
            Staged.Add(day);
        return Task.FromResult(day);
    }

    public Task<StudyDay?> FindPreviousAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        Events.Add("day:previous");
        return Task.FromResult(
            Persisted
                .Where(day => day.LearnerId == learnerId && day.EndUtc <= at)
                .MaxBy(day => day.EndUtc)
        );
    }

    public Task<StudyDay?> ReadDayAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        Events.Add("day:read");
        return Task.FromResult(
            Persisted.SingleOrDefault(day =>
                day.LearnerId == learnerId && day.Window.Contains(at)
            )
        );
    }

    public Task<StudyDay?> ReadPreviousAsync(
        Guid learnerId,
        DateTimeOffset at,
        CancellationToken ct
    )
    {
        Events.Add("day:read-previous");
        return Task.FromResult(
            Persisted
                .Where(day => day.LearnerId == learnerId && day.EndUtc <= at)
                .MaxBy(day => day.EndUtc)
        );
    }

    public Task<StudyDayPreferences> ReadPreferencesAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        Events.Add("preferences:persisted");
        return Task.FromResult(Preferences);
    }

    public Task<IReadOnlyList<DateOnly>> ReadQualifiedDatesAsync(
        Guid learnerId,
        DateOnly endDate,
        CancellationToken ct
    ) =>
        Task.FromResult<IReadOnlyList<DateOnly>>(
            Persisted
                .Where(day =>
                    day.LearnerId == learnerId
                    && day.Date <= endDate
                    && day.QualifiedAt.HasValue
                )
                .Select(day => day.Date)
                .ToArray()
        );

    public void Add(StudyDay day)
    {
        Events.Add("day:add");
        Staged.Add(day);
    }

    public void AddObservation(SessionStudyObservation observation)
    {
        Events.Add("observation:add");
        Observations.Add(observation);
    }

    public void AddGrant(
        Guid learnerId,
        XpGrant grant,
        Guid sourceId,
        DateTimeOffset at
    )
    {
        Events.Add("grant:" + grant.Kind);
        Grants.Add((learnerId, grant, sourceId, at));
    }

    public Task SaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Saves++;
        if (SaveError is { } error)
            throw error;
        foreach (var day in Staged)
        {
            Persisted.RemoveAll(row => row.Id == day.Id);
            Persisted.Add(day);
        }
        return Task.CompletedTask;
    }

    private static StudyDay Copy(StudyDay original)
    {
        var copy = new StudyDay(
            original.Id,
            original.LearnerId,
            original.Window
        );
        foreach (var span in original.Intervals)
            for (var at = span.StartUtc; at < span.EndUtc; )
            {
                var interval = ObservedStudyInterval.Between(at, span.EndUtc);
                copy.Observe(
                    span.Id,
                    interval,
                    original.GoalReachedAt ?? span.EndUtc
                );
                at = interval.EndUtc;
            }
        if (original.CheckedInAt is { } checkIn)
            copy.CheckIn(checkIn);
        if (original.QualifiedAt is { } qualified)
        {
            if (original.QualifyingSessionId is { } session)
                copy.QualifyFromCompletion(session, qualified);
            else if (original.QualifyingReviewLogId is { } review)
                copy.QualifyFromDueReview(review, qualified);
        }
        return copy;
    }
}
