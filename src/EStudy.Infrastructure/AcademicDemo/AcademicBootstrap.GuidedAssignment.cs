using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EStudy.Infrastructure.AcademicDemo;

public static partial class AcademicBootstrap
{
    private static async Task SeedGuidedQuizAssignmentAsync(IServiceProvider services, StudyDbContext db,
        DateTimeOffset now, CancellationToken ct)
    {
        var courseId = Stable("polish-course-first-steps");
        var versionId = LessonRevision(QaV2(Stable("polish-course-first-steps-v1")));
        var assignmentId = Stable("polish-current-first-steps-assignment");

        await using var transaction = await GovernanceSecurityTransaction.BeginAsync(db, ct);
        var publications = services.GetRequiredService<CoursePublicationStore>();
        await publications.AcquireAsync(courseId, PublicationLock.Exclusive, ct);
        if (await db.Set<AcademicAssignment>().AnyAsync(row => row.Id == assignmentId, ct)) return;

        var active = await publications.FindActiveAsync(courseId, ct);
        if (active is null || active.IsBlocked || active.Window.CourseVersionId != versionId) return;
        var identity = services.GetRequiredService<IIdentityAccess>();
        var teacher = await identity.GetActorAsync(Teacher, ct);
        var learner = await identity.GetActorAsync(Student, ct);
        if (teacher is not { AccountKind: "Teacher" } || !teacher.Has(Permissions.Create) || learner?.AccountKind != "Learner") return;

        var course = await services.GetRequiredService<ICourseRepository>().FindAsync(versionId, ct);
        if (course is not { Status: PublicationStatus.Published } || course.AuthorId != Teacher) return;
        var lesson = course.Sections.OrderBy(section => section.Position)
            .SelectMany(section => section.Lessons.OrderBy(item => item.Position)).FirstOrDefault();
        var quiz = lesson?.Blocks.SingleOrDefault(block => block.SchemaVersion == QuizExercise.Version)?.Exercise;
        if (lesson is null || quiz is null) return;

        var enrollments = await (from enrollment in db.Enrollments.AsNoTracking()
                                 join version in db.CourseVersions on enrollment.CourseVersionId equals version.Id
                                 where enrollment.UserId == Student && version.CourseId == courseId
                                 select enrollment).ToArrayAsync(ct);
        if (enrollments.Length == 0)
            db.Enrollments.Add(Enrollment.Create(Stable("polish-current-first-steps-enrollment"), Student,
                versionId, Guid.NewGuid(), now, EnrollmentSource.DemoSeed));
        else if (!enrollments.Any(row => row.CourseVersionId == versionId && row.Status == EnrollmentStatus.Active)) return;

        db.Set<AcademicAssignment>().Add(new()
        {
            Id = assignmentId, Revision = Guid.NewGuid(), AuthorId = Teacher, LearnerId = Student,
            CourseVersionId = versionId, LessonId = lesson.Id, ActivityId = $"quiz:{quiz.Id:D}",
            Title = "Quiz mở đầu · Bước đầu giao tiếp tiếng Anh",
            Instructions = "Mở bài được giao, đọc bài giảng rồi nộp bộ trắc nghiệm. Xem lời giải sau khi nộp.",
            AssignedAt = now, DueAt = now.AddDays(7)
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
