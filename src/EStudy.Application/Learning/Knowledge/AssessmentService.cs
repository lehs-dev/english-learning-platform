using EStudy.Application.Learning.Attempts;
using EStudy.Domain.Common;
using EStudy.Domain.Learning.Attempts;

namespace EStudy.Application.Learning.Knowledge;

public sealed class AssessmentService(
    ICheckStore store,
    IAttemptLessons lessons
)
{
    public async Task<Assessment?> SummaryAsync(
        Guid owner,
        CancellationToken ct
    )
    {
        if (await store.LastPlanAsync(owner, ct) is not long plan)
            return null;
        var stats = await store.ResultsAsync(owner, plan, ct);
        List<CheckPaper> offered = [];
        foreach (var candidate in await store.PapersAsync(owner, plan, ct))
        {
            try
            {
                if (
                    StudyModePolicy.Resolve(
                        await lessons.MaterialAsync(candidate.VersionId, ct),
                        candidate.Mode,
                        "Test"
                    ) == candidate.Mode
                )
                    offered.Add(candidate);
            }
            catch (DomainException)
            {
                continue;
            }
            if (offered.Count >= 6)
                break;
        }
        return new(
            stats,
            stats.Graded >= 3
                && stats.Lessons >= 2
                && stats.TestedUnits == stats.Units,
            offered
        );
    }
}
