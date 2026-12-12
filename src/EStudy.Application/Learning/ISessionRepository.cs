using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface ISessionRepository
{
    Task<ScoringPolicyPin> ReadActiveScoringPolicyAsync(CancellationToken ct);
    Task<bool> IsAcademicTeacherAsync(Guid authorId, CancellationToken ct);

    // Open lookup is tracked: starting over abandons the session it finds.
    Task<Session?> FindOpenAsync(
        Guid enrollmentId,
        Guid lessonId,
        CancellationToken ct
    );
    Task<Session?> FindByIdAsync(Guid sessionId, CancellationToken ct);

    // The recorded answer for a request key, if that key was already used
    // for a completed start or resume. Kept apart from Sessions because a
    // resume answers with a session another key created.
    Task<SessionStartRequest?> FindRequestAsync(
        Guid enrollmentId,
        string requestKey,
        CancellationToken ct
    );
    void Add(Session session);
    void AddRequest(SessionStartRequest request);
}
