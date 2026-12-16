using EStudy.Application.Learning;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SessionStore(StudyDbContext db)
    : ISessionRepository,
        ISessionQueries
{
    public Task<bool> IsAcademicTeacherAsync(
        Guid authorId,
        CancellationToken ct
    ) =>
        db.AccountStates.AnyAsync(
            account =>
                account.UserId == authorId && account.AccountKind == "Teacher",
            ct
        );

    public async Task<ScoringPolicyPin> ReadActiveScoringPolicyAsync(
        CancellationToken ct
    ) =>
        await db.Set<ScoringPolicyVersion>()
            .AsNoTracking()
            .Where(p => p.Status == ScoringPolicyStatus.Active)
            .Select(p => new ScoringPolicyPin(p.Id, p.PassThreshold))
            .SingleAsync(ct);

    public Task<Session?> FindOpenAsync(
        Guid enrollmentId,
        Guid lessonId,
        CancellationToken ct
    ) =>
        db
            .Sessions.Include(s => s.Activities)
            .Include(s => s.AnswerSubmissions)
            .Include(s => s.Assistance)
            .Include(s => s.Completion)
            .AsSingleQuery()
            .SingleOrDefaultAsync(
                s =>
                    s.EnrollmentId == enrollmentId
                    && s.LessonId == lessonId
                    && s.EndedAt == null,
                ct
            );

    public Task<Session?> FindByIdAsync(Guid sessionId, CancellationToken ct) =>
        db
            .Sessions.Include(s => s.Activities)
            .Include(s => s.AnswerSubmissions)
            .Include(s => s.Assistance)
            .Include(s => s.Completion)
            .AsSingleQuery()
            .SingleOrDefaultAsync(s => s.Id == sessionId, ct);

    public Task<SessionStartRequest?> FindRequestAsync(
        Guid enrollmentId,
        string requestKey,
        CancellationToken ct
    ) =>
        db
            .SessionStartRequests.AsNoTracking()
            .SingleOrDefaultAsync(
                r =>
                    r.EnrollmentId == enrollmentId
                    && r.RequestKey == requestKey,
                ct
            );

    public void Add(Session session) => db.Sessions.Add(session);

    public void AddRequest(SessionStartRequest request) =>
        db.SessionStartRequests.Add(request);

    public Task<Guid?> FindOwnedVersionIdAsync(
        Guid sessionId,
        Guid userId,
        CancellationToken ct
    ) =>
        db
            .Sessions.AsNoTracking()
            .Where(session =>
                session.Id == sessionId
                && db.Enrollments.Any(enrollment =>
                    enrollment.Id == session.EnrollmentId
                    && enrollment.UserId == userId
                )
            )
            .Select(session => (Guid?)session.CourseVersionId)
            .SingleOrDefaultAsync(ct);
}
