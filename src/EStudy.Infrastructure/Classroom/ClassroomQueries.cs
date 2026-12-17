using EStudy.Application.Classroom;
using EStudy.Domain.Classroom;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Classroom;

internal sealed class ClassroomQueries(PlatformDbContext db) : IClassroomQueries
{
    public async Task<IReadOnlyList<ClassCard>> OpenClassesAsync(
        Guid? teacherId,
        CancellationToken ct
    ) =>
        await db
            .Database.SqlQuery<ClassCard>(
                $"""
                SELECT ClassId,Title,Description,MinLevel,MaxLevel,TeacherId,DisplayName,AvatarUrl,TopicName,Learners,Lessons,Lectures,Videos,Questions
                FROM classroom.vClassCards WHERE {teacherId} IS NULL OR TeacherId={teacherId} ORDER BY ClassId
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
