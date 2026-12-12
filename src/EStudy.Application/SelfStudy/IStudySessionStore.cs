using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public interface IStudySessionStore
{
    Task<SelfStudySession?> FindOwnedAsync(
        Guid learnerId,
        Guid sessionId,
        CancellationToken ct
    );
    Task<SelfStudySession?> FindInProgressAsync(
        Guid learnerId,
        string activityId,
        string mode,
        string intent,
        CancellationToken ct
    );
    Task InsertAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    );
    Task SaveAsync(
        Guid learnerId,
        SelfStudySession session,
        DateTimeOffset now,
        CancellationToken ct
    );
}
