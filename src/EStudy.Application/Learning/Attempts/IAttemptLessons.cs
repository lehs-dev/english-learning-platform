using EStudy.Domain.Learning.Attempts;

namespace EStudy.Application.Learning.Attempts;

public interface IAttemptLessons
{
    Task<long?> ClassIdAsync(long lessonId, CancellationToken ct);
    Task<AttemptAccess?> AccessAsync(
        Guid learnerId,
        long lessonId,
        long? versionId,
        CancellationToken ct
    );
    Task<AttemptMaterial> MaterialAsync(long versionId, CancellationToken ct);
}
