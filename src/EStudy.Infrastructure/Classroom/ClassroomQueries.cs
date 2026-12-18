using EStudy.Application.Classroom;
using EStudy.Domain.Classroom;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Classroom;

internal sealed class ClassroomQueries(PlatformDbContext db) : IClassroomQueries
{
    public Task<IReadOnlyList<ClassCard>> OpenClassesAsync(
        Guid? teacherId,
        CancellationToken ct
    ) => FindAsync(teacherId, null, 0, "", 0, int.MaxValue, ct);

    public async Task<IReadOnlyList<ClassCard>> FindAsync(
        Guid? teacherId,
        long? topicId,
        byte level,
        string query,
        long after,
        int take,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<ClassCard>(
                $"""
                SELECT TOP ({take}) v.ClassId,v.Title,v.Description,v.MinLevel,v.MaxLevel,v.TeacherId,
                    v.DisplayName,v.AvatarUrl,v.TopicName,v.Learners,v.Lessons,v.Lectures,v.Videos,v.Questions
                FROM classroom.vClassCards v JOIN classroom.Classes c ON c.Id=v.ClassId
                WHERE v.ClassId>{after} AND ({teacherId} IS NULL OR v.TeacherId={teacherId})
                    AND ({topicId} IS NULL OR c.TopicId={topicId})
                    AND ({level}=0 OR {level} BETWEEN v.MinLevel AND v.MaxLevel)
                    AND ({query}=N'' OR CHARINDEX({query},v.Title)>0 OR CHARINDEX({query},v.DisplayName)>0)
                ORDER BY v.ClassId
                """
            )
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TeacherCard>> TeachersAsync(
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQueryRaw<TeacherCard>(
                "SELECT TeacherId,DisplayName,AvatarUrl,Education,Bio,OpenClasses FROM classroom.vTeacherCards ORDER BY DisplayName,TeacherId"
            )
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ClassReview>> ReviewsAsync(
        long classId,
        CancellationToken ct
    ) =>
        await db.Set<ClassReview>()
            .AsNoTracking()
            .Where(r => r.ClassId == classId)
            .OrderBy(r => r.RoundNo)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ClassReview>> PendingAsync(
        CancellationToken ct
    ) =>
        await db.Set<ClassReview>()
            .AsNoTracking()
            .Where(r => r.IsCurrent && r.Outcome == "Pending")
            .OrderBy(r => r.Id)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ClassEnrollment>> ActiveEnrollmentsAsync(
        long classId,
        CancellationToken ct
    ) =>
        await db.Set<ClassEnrollment>()
            .FromSql(
                $"""
                SELECT e.* FROM classroom.Enrollments e JOIN app.vActiveLearners l ON l.UserId=e.LearnerId
                WHERE e.ClassId={classId} AND e.State='Active'
                """
            )
            .AsNoTracking()
            .OrderBy(e => e.JoinedAt)
            .ThenBy(e => e.LearnerId)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<ClassLessonProgress>> ProgressAsync(
        Guid learner,
        long classId,
        CancellationToken ct
    )
    {
        var rows = await db
            .Database.SqlQuery<ClassLessonProgress>(
                $"""
                SELECT v.LessonId,v.VersionId,v.Title,v.SortNo,l.SectionKey,s.Title AS SectionTitle,s.SortNo AS SectionSortNo,
                       p.FirstCompletedAt,h.Id AS LastAttemptId,h.VersionId AS LastVersionId,h.CursorNo,h.UpdatedAt AS LastActivityAt
                FROM catalog.vAvailableLessons v WITH (HOLDLOCK)
                JOIN catalog.Lessons l ON l.Id=v.LessonId
                LEFT JOIN classroom.Sections s ON s.SectionKey=l.SectionKey
                LEFT JOIN study.vLessonProgress p ON p.LearnerId={learner} AND p.LessonId=l.Id
                OUTER APPLY (
                    SELECT TOP (1) a.Id,a.VersionId,a.CursorNo,a.UpdatedAt
                    FROM study.Attempts a JOIN study.vAccessibleAttempts x ON x.AttemptId=a.Id
                    WHERE a.LearnerId={learner} AND a.LessonId=l.Id AND a.State<> 'Abandoned'
                    ORDER BY a.UpdatedAt DESC,a.Id DESC
                ) h
                WHERE v.ClassId={classId}
                ORDER BY s.SortNo,v.SortNo
                """
            )
            .ToListAsync(ct);
        return rows.Select(row =>
                row with
                {
                    FirstCompletedAt = row.FirstCompletedAt is DateTime first
                        ? DateTime.SpecifyKind(first, DateTimeKind.Utc)
                        : null,
                    LastActivityAt = row.LastActivityAt is DateTime last
                        ? DateTime.SpecifyKind(last, DateTimeKind.Utc)
                        : null,
                }
            )
            .ToList();
    }

    public async Task<IReadOnlyList<CommentView>> CommentsAsync(
        long classId,
        long lessonId,
        bool moderator,
        CancellationToken ct
    ) =>
        await db.Set<LessonComment>()
            .Where(c => c.ClassId == classId && c.LessonId == lessonId)
            .OrderBy(c => c.Id)
            .Select(c => new CommentView(
                c.Id,
                c.ParentId,
                c.AuthorId,
                moderator || c.State == "Visible" ? c.Body : null,
                c.State,
                c.CreatedAt,
                c.Stamp
            ))
            .ToListAsync(ct);
}
