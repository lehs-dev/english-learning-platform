using EStudy.Application.Engagement;
using EStudy.Application.Identity;
using EStudy.Core.Tests.SelfStudy;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Learning;

internal static class DailyPlanCharacterizationTests
{
    private static readonly Guid Learner = Guid.Parse(
        "41414141-4141-4141-4141-414141414141"
    );
    private static readonly Actor Actor = new(
        Learner,
        new HashSet<string>(),
        "Learner"
    );
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        8,
        0,
        0,
        TimeSpan.Zero
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Daily-plan characterization",
            (
                "Resumes outrank matching lessons and cannot follow a replacement session",
                ResumePriority
            ),
            (
                "Reviews must match the cycle and fall within the pinned task window",
                ReviewWindow
            ),
            (
                "Daily plan validates account and request before acquiring locks",
                Validation
            ),
            (
                "Receipt replay reads the latest original plan without regenerating or replacing it",
                ReceiptReplay
            ),
            (
                "Reusing a receipt with changed input conflicts before staging a study day",
                ReceiptConflict
            ),
            (
                "Day, revision and pinned planner versions remain preconditions for regeneration",
                Preconditions
            ),
            (
                "Candidate streaming stops at the original budget boundary and failed saves roll back receipts",
                FailedSave
            ),
            (
                "Plan launches require the pinned window, actionable status and available target",
                Launch
            )
        );

    private static (DailyPlanService Service, InMemoryDailyPlans Store) Create()
    {
        var day = new StudyDay(
            Guid.NewGuid(),
            Learner,
            StudyDayWindow.Pin(Now, TimeZoneInfo.Utc, 5)
        );
        var store = new InMemoryDailyPlans(day);
        var profiles = new InMemoryLearnerStudy
        {
            Learning = LearningProfile.Create(
                Learner,
                ProficiencyLevel.A1,
                "Study",
                "US",
                5,
                "UTC",
                "Anonymous",
                null,
                Guid.NewGuid(),
                Now
            ),
        };
        return (
            new(
                store,
                store,
                store,
                store,
                store,
                store,
                new LearnerOnboardingService(profiles),
                new TestClock(Now)
            ),
            store
        );
    }

    private static DailyPlanInput Request(
        InMemoryDailyPlans store,
        Guid? revision = null
    ) => new(Learner, store.Day.Date, Guid.NewGuid(), revision);

    private static PlanCandidate Candidate(string scope, int seconds) =>
        new(
            PlanTaskKind.DueReview,
            scope,
            "Vocabulary",
            seconds,
            Guid.NewGuid(),
            CycleRevision: Guid.NewGuid()
        );

    private static async Task ResumePriority()
    {
        var (service, store) = Create();
        var version = Guid.NewGuid();
        var lesson = Guid.NewGuid();
        var enrollment = Guid.NewGuid();
        var resume = new PlanCandidate(
            PlanTaskKind.Resume,
            "lesson",
            "L",
            60,
            Guid.NewGuid(),
            version,
            lesson,
            enrollment
        );
        store.Resumes = [resume];
        store.Lessons =
        [
            resume with
            {
                Kind = PlanTaskKind.EnrollmentLesson,
                TargetId = lesson,
            },
        ];
        PlanTaskFacts OpenSession(Guid session) =>
            new()
            {
                Open = [(session, version, lesson, enrollment, Now)],
                Enrollments =
                [
                    Enrollment.Create(
                        enrollment,
                        Learner,
                        version,
                        Guid.NewGuid(),
                        Now
                    ),
                ],
            };
        store.Facts = OpenSession(resume.TargetId);
        var result = await service.ChangeAsync(
            Actor,
            Request(store),
            false,
            default
        );
        var task = result.Plan!.Tasks.Single();
        Equal(resume, task.Target);
        Equal("InProgress", task.Status);
        var launch = await service.ResolveAsync(
            Actor,
            result.Plan.Id,
            task.Id,
            default
        );
        Equal<Guid?>(resume.TargetId, launch.OpenSessionId);
        Equal<Guid?>(enrollment, launch.Target.EnrollmentId);
        store.Facts = OpenSession(Guid.NewGuid());
        var refreshed = await service.GetAsync(Actor, null, default);
        Equal("Unavailable", refreshed.Plan!.Tasks.Single().Status);
        await UseCaseErrorAsync(404, "plan.task_not_found", () =>
            service.ResolveAsync(Actor, result.Plan.Id, task.Id, default)
        );
    }

    private static async Task ReviewWindow()
    {
        var (service, store) = Create();
        var review = Candidate("review", 30);
        store.Candidates = [review];
        var view = await service.ChangeAsync(
            Actor,
            Request(store),
            false,
            default
        );
        var task = view.Plan!.Tasks.Single();
        var fact = Guid.NewGuid();
        async Task<PlanTask> WithReview(DateTimeOffset at, Guid? revision)
        {
            store.Facts = new PlanTaskFacts
            {
                Reviews = [(fact, review.TargetId, revision, at)],
            };
            return (
                await service.GetAsync(Actor, null, default)
            ).Plan!.Tasks.Single();
        }
        var completed = await WithReview(task.AddedAt, review.CycleRevision);
        Equal("Completed", completed.Status);
        Equal<Guid?>(fact, completed.CompletionFactId);
        Equal(
            "Unavailable",
            (
                await WithReview(
                    task.AddedAt.AddTicks(-1),
                    review.CycleRevision
                )
            ).Status
        );
        Equal(
            "Unavailable",
            (await WithReview(view.Plan.EndUtc, review.CycleRevision)).Status
        );
        Equal(
            "Unavailable",
            (await WithReview(task.AddedAt, Guid.NewGuid())).Status
        );
    }

    private static async Task Validation()
    {
        var (service, store) = Create();
        await UseCaseErrorAsync(409, "plan.account_changed", () =>
            service.ChangeAsync(
                Actor,
                Request(store) with
                {
                    ExpectedAccountId = Guid.NewGuid(),
                },
                false,
                default
            )
        );
        await UseCaseErrorAsync(400, "plan.invalid_request", () =>
            service.ChangeAsync(
                Actor,
                Request(store) with
                {
                    RequestId = Guid.Empty,
                },
                false,
                default
            )
        );
        Equal(0, store.Events.Count);
    }

    private static async Task ReceiptReplay()
    {
        var (service, store) = Create();
        store.Candidates = [Candidate("first", 30)];
        var request = Request(store);
        var first = await service.ChangeAsync(Actor, request, false, default);
        Equal(
            "shared-security,study-day-lock,receipt,stage-day,save,commit",
            string.Join(',', store.Events)
        );
        var revision = Guid.NewGuid();
        store.Plan = store.Plan! with
        {
            Revision = revision,
            Selection = new(
                [
                    store.Plan!.Selection.Tasks.Single() with
                    {
                        Status = "Unavailable",
                    },
                ],
                []
            ),
        };
        store.Events.Clear();
        var replay = await service.ChangeAsync(Actor, request, false, default);
        Equal(first.Plan!.Id, replay.Plan!.Id);
        Equal(revision, replay.Plan.Revision);
        Equal("Empty", replay.Plan.State);
        Equal(
            "Học liệu không khả dụng",
            replay.Plan.Tasks.Single().Target.Title
        );
        Equal(1, store.Writes);
        Equal(1, store.StagedDays);
        Equal(
            "shared-security,study-day-lock,receipt,commit",
            string.Join(',', store.Events)
        );
    }

    private static async Task ReceiptConflict()
    {
        var (service, store) = Create();
        var request = Request(store);
        await service.ChangeAsync(Actor, request, false, default);
        await UseCaseErrorAsync(409, "plan.request_conflict", () =>
            service.ChangeAsync(
                Actor,
                request with
                {
                    ExpectedDate = request.ExpectedDate.AddDays(1),
                },
                false,
                default
            )
        );
        Equal(1, store.StagedDays);
        Equal(1, store.Commits);
        Equal(false, store.Transaction!.Committed);
        Equal(true, store.Transaction.Disposed);
    }

    private static async Task Preconditions()
    {
        var (service, store) = Create();
        await UseCaseErrorAsync(409, "plan.day_changed", () =>
            service.ChangeAsync(
                Actor,
                Request(store) with
                {
                    ExpectedDate = store.Day.Date.AddDays(-1),
                },
                false,
                default
            )
        );
        store.Plan = DailyPlanState
            .Create(Learner, store.Day)
            .Replace(new([], []));
        await UseCaseErrorAsync(409, "plan.revision_changed", () =>
            service.ChangeAsync(
                Actor,
                Request(store, Guid.NewGuid()),
                true,
                default
            )
        );
        store.Plan = store.Plan with { PlannerVersion = "unavailable" };
        await UseCaseErrorAsync(409, "plan.version_unavailable", () =>
            service.ChangeAsync(
                Actor,
                Request(store, store.Plan.Revision),
                true,
                default
            )
        );
        Equal(0, store.YieldedCandidates);
        Equal(0, store.Writes);
    }

    private static async Task FailedSave()
    {
        var (service, store) = Create();
        store.Candidates =
        [
            Candidate("fills-budget", 300),
            Candidate("first-over-budget", 30),
            Candidate("must-not-be-read", 30),
        ];
        store.FailSave = true;
        await ThrowsAsync<IOException>(() =>
            service.ChangeAsync(Actor, Request(store), false, default)
        );
        Equal(2, store.YieldedCandidates);
        Equal<DailyPlanState?>(null, store.Plan);
        Equal(0, store.Receipts.Count);
        Equal(0, store.Commits);
        Equal(true, store.Transaction!.Disposed);
    }

    private static async Task Launch()
    {
        var (service, store) = Create();
        var task = new PlanTask(
            Guid.NewGuid(),
            Candidate("review", 30),
            Now.AddMinutes(-1),
            "Pending"
        );
        store.Plan = DailyPlanState
            .Create(Learner, store.Day)
            .Replace(new([task], []));
        var plan = store.Plan;
        store.Plan = plan with { EndUtc = Now };
        await UseCaseErrorAsync(404, "plan.task_not_found", () =>
            service.ResolveAsync(Actor, plan.Id, task.Id, default)
        );
        store.Plan = plan;
        store.Meaning = null;
        await UseCaseErrorAsync(404, "plan.task_not_found", () =>
            service.ResolveAsync(Actor, plan.Id, task.Id, default)
        );
        store.Meaning = "Meaning";
        var result = await service.ResolveAsync(
            Actor,
            plan.Id,
            task.Id,
            default
        );
        Equal("Meaning", result.Meaning);
        Equal(task.Target.TargetId, result.Target.TargetId);
        store.Plan = plan with
        {
            Selection = new([task with { Status = "Completed" }], []),
        };
        await UseCaseErrorAsync(404, "plan.task_not_found", () =>
            service.ResolveAsync(Actor, plan.Id, task.Id, default)
        );
    }
}
