using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public interface IDailyPlanQueries
{
    Task<PlanTask[]> ProjectAsync(
        DailyPlanState plan,
        DateTimeOffset now,
        CancellationToken ct,
        Guid? taskId = null
    );
    IAsyncEnumerable<PlanCandidate> CandidatesAsync(
        Guid learnerId,
        DateTimeOffset now,
        DateTimeOffset endUtc,
        CancellationToken ct
    );
    Task<string?> ReadDueMeaningAsync(
        Guid learnerId,
        PlanCandidate target,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task<string?> ReadNewMeaningAsync(Guid entryId, CancellationToken ct);
    Task<DateTimeOffset?> ReadAssignmentTimeAsync(
        Guid learnerId,
        Guid assignmentId,
        CancellationToken ct
    );
    Task<Guid?> FindOpenSessionAsync(
        Guid learnerId,
        PlanCandidate target,
        DateTimeOffset? assignedAt,
        CancellationToken ct
    );
    Task<Guid?> FindEnrollmentAsync(
        Guid learnerId,
        Guid? versionId,
        CancellationToken ct
    );
}
