using System.Runtime.CompilerServices;
using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Engagement;

namespace EStudy.Core.Tests.Learning;

internal sealed class InMemoryDailyPlans(StudyDay day)
    : IDailyPlanStore,
        IDailyPlanQueries,
        IDailyPlanCandidates,
        IStudyDayTransactions,
        IStudyDayQueries,
        IStudyDayStaging
{
    internal StudyDay Day { get; set; } = day;
    internal DailyPlanState? Plan { get; set; }
    internal Dictionary<Guid, DailyPlanReceiptSnapshot> Receipts
    {
        get;
        private set;
    } = [];
    internal PlanCandidate[] Resumes { get; set; } = [];
    internal PlanCandidate[] Lessons { get; set; } = [];
    internal PlanCandidate[] Candidates { get; set; } = [];
    internal string? Meaning { get; set; } = "Meaning";
    internal bool FailSave { get; set; }
    internal int StagedDays { get; private set; }
    internal int YieldedCandidates { get; private set; }
    internal int Writes { get; private set; }
    internal int Commits { get; private set; }
    internal List<string> Events { get; } = [];
    internal TestApplicationTransaction? Transaction { get; private set; }

    public Task<IApplicationTransaction> BeginSharedGovernanceAsync(
        CancellationToken ct
    )
    {
        Events.Add("shared-security");
        var before = Plan;
        var receipts = new Dictionary<Guid, DailyPlanReceiptSnapshot>(Receipts);
        Transaction = new(
            () =>
            {
                Events.Add("commit");
                Commits++;
            },
            () =>
            {
                Plan = before;
                Receipts = receipts;
            }
        );
        return Task.FromResult<IApplicationTransaction>(Transaction);
    }

    public Task AcquireAsync(Guid learnerId, CancellationToken ct)
    {
        Events.Add("study-day-lock");
        return Task.CompletedTask;
    }

    public bool HasTransaction => Transaction is { Disposed: false };

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct) =>
        throw new InvalidOperationException(
            "Daily plans require governance before the learner lock."
        );

    public Task<StudyDaySummary> CurrentAsync(
        Guid learnerId,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        Task.FromResult(
            new StudyDaySummary(
                Day.Date,
                Day.TimeZoneId,
                Day.GoalMinutes,
                0,
                false,
                false,
                0
            )
        );

    public Task<StudyDay> StageDayAsync(
        Guid learnerId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        Events.Add("stage-day");
        StagedDays++;
        return Task.FromResult(Day);
    }

    public Task<DailyPlanState?> ReadForDateAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Plan?.LearnerId == learnerId && Plan.Date == date ? Plan : null
        );

    public Task<DailyPlanState?> FindForUpdateAsync(
        Guid learnerId,
        DateOnly date,
        CancellationToken ct
    ) => ReadForDateAsync(learnerId, date, ct);

    public Task<DailyPlanState?> ReadAsync(
        Guid learnerId,
        Guid planId,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Plan?.LearnerId == learnerId && Plan.Id == planId ? Plan : null
        );

    public Task<DailyPlanReceiptSnapshot?> FindReceiptAsync(
        Guid learnerId,
        Guid requestId,
        CancellationToken ct
    )
    {
        Events.Add("receipt");
        return Task.FromResult(Receipts.GetValueOrDefault(requestId));
    }

    public void Add(DailyPlanState plan) => Plan = plan;

    public void Replace(DailyPlanState plan) => Plan = plan;

    public void AddReceipt(
        Guid learnerId,
        Guid requestId,
        Guid planId,
        DateOnly date,
        Guid? expectedRevision
    ) => Receipts.Add(requestId, new(planId, date, expectedRevision));

    public Task SaveAsync(CancellationToken ct)
    {
        Events.Add("save");
        Writes++;
        if (FailSave)
            throw new IOException("Injected plan persistence failure.");
        return Task.CompletedTask;
    }

    internal PlanTaskFacts? Facts { get; set; }

    public Task<PlanTaskFacts> LoadFactsAsync(
        DailyPlanState plan,
        PlanTask[] pending,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        Task.FromResult(
            Facts
                ?? new PlanTaskFacts
                {
                    Due = pending
                        .Where(t => t.Target.Kind == PlanTaskKind.DueReview)
                        .Select(t =>
                            (t.Target.TargetId, t.Target.CycleRevision!.Value)
                        )
                        .ToHashSet(),
                }
        );

    public IAsyncEnumerable<PlanCandidate> ResumesAsync(
        Guid learnerId,
        CancellationToken ct
    ) => Resumes.ToAsyncEnumerable();

    public IAsyncEnumerable<PlanCandidate> AssignmentsAsync(
        Guid learnerId,
        DateTimeOffset endUtc,
        CancellationToken ct
    ) => AsyncEnumerable.Empty<PlanCandidate>();

    public IAsyncEnumerable<PlanCandidate> CurriculumAsync(
        Guid learnerId,
        DateTimeOffset now,
        CancellationToken ct
    ) => AsyncEnumerable.Empty<PlanCandidate>();

    public IAsyncEnumerable<PlanCandidate> EnrollmentLessonsAsync(
        Guid learnerId,
        CancellationToken ct
    ) => Lessons.ToAsyncEnumerable();

    public async IAsyncEnumerable<PlanCandidate> DueReviewsAsync(
        Guid learnerId,
        DateTimeOffset now,
        [EnumeratorCancellation] CancellationToken ct
    )
    {
        foreach (var candidate in Candidates)
        {
            ct.ThrowIfCancellationRequested();
            YieldedCandidates++;
            yield return candidate;
        }
        await Task.CompletedTask;
    }

    public Task<string?> ReadDueMeaningAsync(
        Guid learnerId,
        PlanCandidate target,
        DateTimeOffset now,
        CancellationToken ct
    ) => Task.FromResult(Meaning);

    public Task<string?> ReadNewMeaningAsync(
        Guid entryId,
        CancellationToken ct
    ) => Task.FromResult(Meaning);
}
