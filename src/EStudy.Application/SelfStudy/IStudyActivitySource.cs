using EStudy.Application.SelfStudy;
using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public interface IStudyActivitySource
{
    Task RequireReadyLearnerAsync(Guid learnerId, CancellationToken ct);
    Task<StudyActivityDefinition> ResolveAsync(
        Guid learnerId,
        StartStudySessionRequest request,
        DateTimeOffset now,
        CancellationToken ct
    );
}
