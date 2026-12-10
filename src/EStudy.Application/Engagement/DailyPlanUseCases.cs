using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public sealed record DailyPlanInput(Guid ExpectedAccountId, DateOnly ExpectedDate, Guid RequestId, Guid? ExpectedRevision);
public sealed record DailyPlanView(Guid AccountId, DateOnly Date, DailyPlanDetail? Plan);
public sealed record DailyPlanDetail(Guid Id, Guid Revision, DateOnly Date, string TimeZoneId, int GoalMinutes,
    DateTimeOffset StartUtc, DateTimeOffset EndUtc, string PlannerVersion, string DurationVersion, string State,
    int EstimatedSeconds, IReadOnlyList<PlanTask> Tasks, IReadOnlyList<PlanSkip> Skipped);
public sealed record DailyPlanLaunch(Guid AccountId, Guid PlanId, Guid TaskId, PlanCandidate Target,
    Guid? OpenSessionId, string? Meaning);
public interface IDailyPlanStore
{
    Task<DailyPlanView> GetAsync(Guid learnerId, DateOnly? date, CancellationToken ct);
    Task<DailyPlanView> ChangeAsync(Guid learnerId, DailyPlanInput input, bool regenerate, CancellationToken ct);
    Task<DailyPlanLaunch> ResolveAsync(Guid learnerId, Guid planId, Guid taskId, CancellationToken ct);
}
public sealed class DailyPlanUseCases(IDailyPlanStore store, LearnerOnboarding onboarding)
{
    public async Task<DailyPlanView> GetAsync(Actor actor, DateOnly? date, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        return await store.GetAsync(actor.Id, date, ct);
    }
    public async Task<DailyPlanView> ChangeAsync(Actor actor, DailyPlanInput input, bool regenerate, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (input.ExpectedAccountId != actor.Id)
            throw new UseCaseException(409, "plan.account_changed", "Account changed. Reload before continuing.");
        if (input.RequestId == Guid.Empty || input.ExpectedDate == default ||
            regenerate != input.ExpectedRevision.HasValue || input.ExpectedRevision == Guid.Empty)
            throw new UseCaseException(400, "plan.invalid_request", "Date, request ID and appropriate revision are required.");
        return await store.ChangeAsync(actor.Id, input, regenerate, ct);
    }
    public async Task<DailyPlanLaunch> ResolveAsync(Actor actor, Guid planId, Guid taskId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        return await store.ResolveAsync(actor.Id, planId, taskId, ct);
    }
}
