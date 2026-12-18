using EStudy.Application.Classroom;
using EStudy.Domain.Classroom;
using EStudy.Domain.Identity.Profiles;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Classroom;

internal sealed class SqlClassroomStore(PlatformDbContext db)
    : IClassroomStore,
        ILessonCommentStore
{
    public Task<bool> HasMaterialAsync(
        long classId,
        bool publishedOnly,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<long>(
                $"""
                SELECT l.Id AS [Value] FROM catalog.Lessons l
                JOIN catalog.LessonVersions v ON v.LessonId=l.Id
                WHERE l.ClassId={classId} AND l.Visibility='Active'
                  AND (v.State='Live' OR ({publishedOnly}=0 AND v.State='Draft'))
                  AND NOT EXISTS (SELECT 1 FROM catalog.vPublishIssues i WHERE i.VersionId=v.Id)
                """
            )
            .AnyAsync(ct);

    public Task<TeachingClass?> FindAsync(long id, CancellationToken ct) =>
        db.Set<TeachingClass>().SingleOrDefaultAsync(c => c.Id == id, ct);

    public Task<ClassReview?> CurrentAsync(
        long classId,
        CancellationToken ct
    ) =>
        db.Set<ClassReview>()
            .SingleOrDefaultAsync(c => c.ClassId == classId && c.IsCurrent, ct);

    public Task<ClassEnrollment?> EnrollmentAsync(
        long classId,
        Guid learner,
        CancellationToken ct
    ) =>
        db.Set<ClassEnrollment>()
            .SingleOrDefaultAsync(
                c => c.ClassId == classId && c.LearnerId == learner,
                ct
            );

    public Task<bool> TeacherActiveAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        (
            from t in db.Set<TeacherProfile>()
            join p in db.Set<AccountProfile>() on t.UserId equals p.UserId
            where
                t.UserId == teacherId
                && t.State == "Active"
                && (p.AccountKind == "Teacher" || p.AccountKind == "Learner")
                && p.State == "Active"
            select t.UserId
        ).AnyAsync(ct);

    public Task<bool> SectionExistsAsync(
        long classId,
        Guid sectionKey,
        CancellationToken ct
    ) =>
        db.Set<ClassSection>()
            .AnyAsync(
                c => c.ClassId == classId && c.SectionKey == sectionKey,
                ct
            );

    public Task<bool> AvailableAsync(
        long classId,
        long lessonId,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<long>(
                $"SELECT LessonId AS [Value] FROM catalog.vAvailableLessons WITH (HOLDLOCK) WHERE ClassId={classId} AND LessonId={lessonId}"
            )
            .AnyAsync(ct);

    public Task<LessonComment?> FindAsync(
        long lessonId,
        long id,
        CancellationToken ct
    ) =>
        db.Set<LessonComment>()
            .SingleOrDefaultAsync(
                c => c.Id == id && c.LessonId == lessonId,
                ct
            );

    public void Add(TeachingClass classroom) => db.Add(classroom);

    public void Add(ClassReview review) => db.Add(review);

    public void Add(ClassEnrollment enrollment) => db.Add(enrollment);

    public void Add(ClassSection section) => db.Add(section);

    public void Add(LessonComment comment) => db.Add(comment);
}
