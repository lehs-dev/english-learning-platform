using EStudy.Application.Learning;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class ProgressStore(StudyDbContext db)
    : IProgressQueries,
        ILearnerHomeQueries
{
    internal static IQueryable<Session> CompletedSessions(StudyDbContext db) =>
        db
            .Sessions.AsNoTracking()
            .Where(s =>
                s.Status == SessionStatus.Completed && s.Completion != null
            );

    public Task<OpenLearningSessionDto?> LatestOpenSessionAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        (
            from session in db.Sessions.AsNoTracking()
            join enrollment in db.Enrollments.AsNoTracking()
                on session.EnrollmentId equals enrollment.Id
            join version in db.CourseVersions.AsNoTracking()
                on session.CourseVersionId equals version.Id
            where
                enrollment.UserId == learnerId
                && enrollment.CourseVersionId == session.CourseVersionId
                && enrollment.Status != EnrollmentStatus.Withdrawn
                && version.Status == PublicationStatus.Published
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == version.Id)
                && session.EndedAt == null
                && (
                    session.Status == SessionStatus.Active
                    || session.Status == SessionStatus.Paused
                )
            orderby session.LastActivityAt descending, session.Id
            select new OpenLearningSessionDto(
                session.Id,
                session.LessonTitle,
                session.Status.ToString()
            )
        ).FirstOrDefaultAsync(ct);

    public Task<long> TotalXpAsync(Guid learnerId, CancellationToken ct) =>
        db.Set<XpLedgerEntry>()
            .AsNoTracking()
            .Where(entry => entry.LearnerId == learnerId)
            .SumAsync(entry => (long)entry.Delta, ct);

    public async Task<IReadOnlyList<ProgressEnrollmentDto>> EnrollmentsAsync(
        Guid userId,
        int offset,
        int take,
        CancellationToken ct
    )
    {
        var completed = CompletedSessions(db);
        var rows = await (
            from enrollment in db.Enrollments.AsNoTracking()
            join version in db.CourseVersions.AsNoTracking()
                on enrollment.CourseVersionId equals version.Id
            where enrollment.UserId == userId
            orderby enrollment.EnrolledAt descending, enrollment.Id
            select new
            {
                enrollment.Id,
                version.CourseId,
                enrollment.CourseVersionId,
                version.Number,
                version.Title,
                Total = version.Lessons.Count,
                Completed = completed
                    .Where(s => s.EnrollmentId == enrollment.Id)
                    .Select(s => s.LessonId)
                    .Distinct()
                    .Count(),
                Passed = completed
                    .Where(s =>
                        s.EnrollmentId == enrollment.Id
                        && s.Completion!.Passed == true
                    )
                    .Select(s => s.LessonId)
                    .Distinct()
                    .Count(),
                enrollment.EnrolledAt,
            }
        )
            .Skip(offset)
            .Take(take)
            .ToListAsync(ct);
        return rows.Select(r => new ProgressEnrollmentDto(
                r.Id,
                r.CourseId,
                r.CourseVersionId,
                r.Number,
                r.Title,
                r.Total,
                r.Completed,
                r.Passed,
                r.Total == 0 ? 0 : 100m * r.Completed / r.Total,
                r.EnrolledAt
            ))
            .ToArray();
    }

    public async Task<IReadOnlyList<ProgressLessonDto>?> LessonsAsync(
        Guid userId,
        Guid enrollmentId,
        int offset,
        int take,
        CancellationToken ct
    )
    {
        var enrollment = await OwnedEnrollmentAsync(userId, enrollmentId, ct);
        if (enrollment is null)
            return null;
        var completed = CompletedSessions(db)
            .Where(s => s.EnrollmentId == enrollmentId);
        var open = db
            .Sessions.AsNoTracking()
            .Where(s =>
                s.EnrollmentId == enrollmentId
                && s.CourseVersionId == enrollment.CourseVersionId
                && s.EndedAt == null
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(block => block.CourseVersionId == s.CourseVersionId)
                && (
                    s.Status == SessionStatus.Active
                    || s.Status == SessionStatus.Paused
                )
            );
        var lessons =
            from lesson in db.Set<Lesson>().AsNoTracking()
            join section in db.Set<Section>().AsNoTracking()
                on lesson.SectionId equals section.Id
            where
                EF.Property<Guid>(lesson, "CourseVersionId")
                == enrollment.CourseVersionId
            orderby section.Position, lesson.Position, lesson.Id
            select new
            {
                lesson.Id,
                lesson.Title,
                SectionPosition = section.Position,
                LessonPosition = lesson.Position,
            };
        return await lessons
            .Skip(offset)
            .Take(take)
            .Select(lesson => new ProgressLessonDto(
                lesson.Id,
                lesson.Title,
                lesson.SectionPosition,
                lesson.LessonPosition,
                completed.Any(s => s.LessonId == lesson.Id),
                completed.Any(s =>
                    s.LessonId == lesson.Id && s.Completion!.Passed == true
                ),
                completed
                    .Where(s => s.LessonId == lesson.Id)
                    .Max(s => s.Completion!.ScorePercent),
                completed
                    .Where(s => s.LessonId == lesson.Id)
                    .OrderByDescending(s => s.CompletedAt)
                    .ThenBy(s => s.Id)
                    .Select(s => (Guid?)s.Id)
                    .FirstOrDefault(),
                completed
                    .Where(s => s.LessonId == lesson.Id)
                    .Min(s => s.CompletedAt),
                open.Where(s => s.LessonId == lesson.Id)
                    .Select(s => (Guid?)s.Id)
                    .FirstOrDefault()
            ))
            .ToListAsync(ct);
    }

    public async Task<CourseProgressSummary?> CourseSummaryAsync(
        Guid userId,
        Guid enrollmentId,
        CancellationToken ct
    )
    {
        var enrollment = await OwnedEnrollmentAsync(userId, enrollmentId, ct);
        if (enrollment is null)
            return null;
        var lessons = db.Set<Lesson>()
            .AsNoTracking()
            .Where(lesson =>
                EF.Property<Guid>(lesson, "CourseVersionId")
                == enrollment.CourseVersionId
            );
        var total = await lessons.CountAsync(ct);
        var completed = await CompletedSessions(db)
            .Where(session =>
                session.EnrollmentId == enrollmentId
                && session.CourseVersionId == enrollment.CourseVersionId
                && lessons.Any(lesson => lesson.Id == session.LessonId)
            )
            .GroupBy(session => session.LessonId)
            .Select(group => new
            {
                first = group.Min(session => session.CompletedAt),
                passed = group.Any(session =>
                    session.Completion!.Passed == true
                ),
            })
            .ToArrayAsync(ct);
        return new(
            total,
            completed.Length,
            completed.Count(row => row.passed),
            total > 0 && completed.Length == total
                ? completed.Max(row => row.first)
                : null
        );
    }

    public async Task<IReadOnlyList<ProgressActivityDto>?> ActivityAsync(
        Guid userId,
        Guid enrollmentId,
        int offset,
        int take,
        CancellationToken ct
    )
    {
        if (await OwnedEnrollmentAsync(userId, enrollmentId, ct) is null)
            return null;
        return await CompletedSessions(db)
            .Where(s => s.EnrollmentId == enrollmentId)
            .OrderByDescending(s => s.CompletedAt)
            .ThenBy(s => s.Id)
            .Skip(offset)
            .Take(take)
            .Select(s => new ProgressActivityDto(
                s.Id,
                s.CourseVersionId,
                s.LessonId,
                s.LessonTitle,
                s.Mode.ToString(),
                s.Completion!.EarnedPoints,
                s.Completion.MaxPoints,
                s.Completion.ScorePercent,
                s.Completion.Passed,
                s.EffectivePassThreshold,
                s.CompletedAt!.Value
            ))
            .ToListAsync(ct);
    }

    private Task<Enrollment?> OwnedEnrollmentAsync(
        Guid userId,
        Guid enrollmentId,
        CancellationToken ct
    ) =>
        db
            .Enrollments.AsNoTracking()
            .SingleOrDefaultAsync(
                e => e.Id == enrollmentId && e.UserId == userId,
                ct
            );
}
