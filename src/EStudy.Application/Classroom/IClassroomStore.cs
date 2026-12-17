using EStudy.Domain.Classroom;

namespace EStudy.Application.Classroom;

public interface IClassroomStore
{
    Task<TeachingClass?> FindAsync(long id, CancellationToken ct);
    Task<ClassReview?> CurrentAsync(long classId, CancellationToken ct);
    Task<ClassEnrollment?> EnrollmentAsync(
        long classId,
        Guid learner,
        CancellationToken ct
    );
    Task<bool> TeacherActiveAsync(Guid teacherId, CancellationToken ct);
    Task<bool> SectionExistsAsync(
        long classId,
        Guid sectionKey,
        CancellationToken ct
    );
    void Add(TeachingClass classroom);
    void Add(ClassReview review);
    void Add(ClassEnrollment enrollment);
    void Add(ClassSection section);
}
