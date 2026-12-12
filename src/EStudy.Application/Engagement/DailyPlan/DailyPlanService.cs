using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed class DailyPlanService(
    IDailyPlanStore store,
    IDailyPlanQueries queries,
    IStudyDayTransactions dayTransactions,
    IStudyDayQueries studyDays,
    IStudyDayStaging staging,
    LearnerOnboardingService onboarding,
    TimeProvider clock
)
{
    public async Task<DailyPlanView> GetAsync(
        Actor actor,
        DateOnly? date,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        await using var transaction = await store.BeginAsync(ct);
        await dayTransactions.AcquireAsync(actor.Id, ct);
        var now = clock.GetUtcNow();
        var currentDate = (
            await studyDays.CurrentAsync(actor.Id, now, ct)
        ).Date;
        var requested = date ?? currentDate;
        var plan = await store.ReadForDateAsync(actor.Id, requested, ct);
        var view = new DailyPlanView(
            actor.Id,
            requested,
            plan is null ? null : await ViewAsync(plan, now, ct)
        );
        await transaction.CommitAsync(ct);
        return view;
    }

    public async Task<DailyPlanView> ChangeAsync(
        Actor actor,
        DailyPlanInput request,
        bool regenerate,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (request.ExpectedAccountId != actor.Id)
            throw new UseCaseException(
                409,
                "plan.account_changed",
                "Account changed. Reload before continuing."
            );
        if (
            request.RequestId == Guid.Empty
            || request.ExpectedDate == default
            || regenerate != request.ExpectedRevision.HasValue
            || request.ExpectedRevision == Guid.Empty
        )
            throw new UseCaseException(
                400,
                "plan.invalid_request",
                "Date, request ID and appropriate revision are required."
            );
        await using var transaction = await store.BeginAsync(ct);
        await dayTransactions.AcquireAsync(actor.Id, ct);
        var now = clock.GetUtcNow();
        var replay = await store.FindReceiptAsync(
            actor.Id,
            request.RequestId,
            ct
        );
        if (replay is not null)
        {
            if (
                replay.Date != request.ExpectedDate
                || replay.ExpectedRevision != request.ExpectedRevision
            )
                throw new UseCaseException(
                    409,
                    "plan.request_conflict",
                    "Request ID was already used."
                );
            var recorded = await store.ReadAsync(actor.Id, replay.PlanId, ct)
                ?? throw new InvalidOperationException(
                    "Sequence contains no elements."
                );
            // A replay reads the current projection of the original plan identity.
            var replayView = await ViewAsync(recorded, now, ct);
            await transaction.CommitAsync(ct);
            return new(actor.Id, recorded.Date, replayView);
        }
        var day = await staging.StageDayAsync(actor.Id, now, ct);
        if (day.Date != request.ExpectedDate)
            throw new UseCaseException(
                409,
                "plan.day_changed",
                "Study day changed. Reload."
            );
        var plan = await store.FindForUpdateAsync(actor.Id, day.Date, ct);
        if (
            regenerate
            && (plan is null || plan.Revision != request.ExpectedRevision)
        )
            throw new UseCaseException(
                409,
                "plan.revision_changed",
                "Plan changed. Reload."
            );
        if (plan is null || regenerate)
        {
            var previous = plan is null
                ? Array.Empty<PlanTask>()
                : await queries.ProjectAsync(plan, now, ct);
            if (plan is null)
            {
                plan = DailyPlanState.Create(actor.Id, day);
                store.Add(plan);
            }
            if (
                plan.PlannerVersion != DailyPlanner.Version
                || plan.DurationVersion != PlanDurationV1.Version
            )
                throw new UseCaseException(
                    409,
                    "plan.version_unavailable",
                    "Pinned planner version is unavailable."
                );
            var selection = new PlanSelectionBuilder(
                plan.GoalMinutes * 60,
                previous,
                now
            );
            await foreach (
                var candidate in queries.CandidatesAsync(
                    actor.Id,
                    now,
                    plan.EndUtc,
                    ct
                )
            )
            {
                var remainingBefore = selection.RemainingSeconds;
                selection.Consider(candidate);
                // No supported source fits below duration/1's minimum review time.
                if (
                    remainingBefore < PlanDurationV1.DueReviewSeconds
                    && candidate.Seconds is > 0
                )
                    break;
            }
            plan = plan.Replace(selection.Finish());
            store.Replace(plan);
        }
        store.AddReceipt(
            actor.Id,
            request.RequestId,
            plan.Id,
            day.Date,
            request.ExpectedRevision
        );
        await store.SaveAsync(ct);
        var view = await ViewAsync(plan, now, ct);
        await transaction.CommitAsync(ct);
        return new(actor.Id, day.Date, view);
    }

    public async Task<DailyPlanLaunch> ResolveAsync(
        Actor actor,
        Guid planId,
        Guid taskId,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        await using var transaction = await store.BeginAsync(ct);
        await dayTransactions.AcquireAsync(actor.Id, ct);
        var now = clock.GetUtcNow();
        var plan = await store.ReadAsync(actor.Id, planId, ct);
        if (plan is null || now < plan.StartUtc || now >= plan.EndUtc)
            throw NotFound();
        var task = (
            await queries.ProjectAsync(plan, now, ct, taskId)
        ).SingleOrDefault();
        if (task is null || task.Status is not ("Pending" or "InProgress"))
            throw NotFound();
        var target = task.Target;
        Guid? open = null;
        string? meaning = null;
        if (target.Kind == PlanTaskKind.DueReview)
            meaning = await queries.ReadDueMeaningAsync(
                actor.Id,
                target,
                now,
                ct
            ) ?? throw NotFound();
        else if (target.Kind == PlanTaskKind.NewVocabulary)
            meaning = await queries.ReadNewMeaningAsync(target.TargetId, ct)
                ?? throw NotFound();
        else
        {
            var assignedAt =
                target.Kind == PlanTaskKind.Assignment
                    ? await queries.ReadAssignmentTimeAsync(
                        actor.Id,
                        target.TargetId,
                        ct
                    )
                    : null;
            open = await queries.FindOpenSessionAsync(
                actor.Id,
                target,
                assignedAt,
                ct
            );
            var enrollment = await queries.FindEnrollmentAsync(
                actor.Id,
                target.CourseVersionId,
                ct
            );
            target = target with { EnrollmentId = enrollment };
        }
        await transaction.CommitAsync(ct);
        return new(actor.Id, planId, taskId, target, open, meaning);
    }

    private async Task<DailyPlanDetail> ViewAsync(
        DailyPlanState plan,
        DateTimeOffset now,
        CancellationToken ct
    ) =>
        DailyPlanProjection.Project(
            plan,
            await queries.ProjectAsync(plan, now, ct)
        );

    private static UseCaseException NotFound() =>
        new(404, "plan.task_not_found", "Task is not available.");
}
