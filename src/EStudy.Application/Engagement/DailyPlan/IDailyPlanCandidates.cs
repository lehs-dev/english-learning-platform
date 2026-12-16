using EStudy.Domain.Engagement;

namespace EStudy.Application.Engagement;

public interface IDailyPlanCandidates
{
    IAsyncEnumerable<PlanCandidate> ResumesAsync(
        Guid learnerId,
        CancellationToken ct
    );
    IAsyncEnumerable<PlanCandidate> AssignmentsAsync(
        Guid learnerId,
        DateTimeOffset endUtc,
        CancellationToken ct
    );
    IAsyncEnumerable<PlanCandidate> DueReviewsAsync(
        Guid learnerId,
        DateTimeOffset now,
        CancellationToken ct
    );
    IAsyncEnumerable<PlanCandidate> CurriculumAsync(
        Guid learnerId,
        DateTimeOffset now,
        CancellationToken ct
    );
    IAsyncEnumerable<PlanCandidate> EnrollmentLessonsAsync(
        Guid learnerId,
        CancellationToken ct
    );
}
