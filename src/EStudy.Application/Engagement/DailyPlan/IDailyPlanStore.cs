namespace EStudy.Application.Engagement;

public interface IDailyPlanStore
{
    Task<DailyPlanView> GetAsync(
        Guid learnerId,
        DateOnly? date,
        CancellationToken ct
    );
    Task<DailyPlanView> ChangeAsync(
        Guid learnerId,
        DailyPlanInput input,
        bool regenerate,
        CancellationToken ct
    );
    Task<DailyPlanLaunch> ResolveAsync(
        Guid learnerId,
        Guid planId,
        Guid taskId,
        CancellationToken ct
    );
}
