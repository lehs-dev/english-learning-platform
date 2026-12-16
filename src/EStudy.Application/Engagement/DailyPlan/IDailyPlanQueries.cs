using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public interface IDailyPlanQueries
{
    Task<PlanTaskFacts> LoadFactsAsync(
        DailyPlanState plan,
        PlanTask[] pending,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<string?> ReadDueMeaningAsync(
        Guid learnerId,
        PlanCandidate target,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<string?> ReadNewMeaningAsync(Guid entryId, CancellationToken ct);
}
