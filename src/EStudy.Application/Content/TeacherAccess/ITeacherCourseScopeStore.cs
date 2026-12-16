using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Content;

public interface ITeacherCourseScopeStore
{
    Task<TeacherCourseScopeTarget?> FindTargetAsync(
        Guid versionId,
        CancellationToken ct
    );
    Task<bool> HasConflictingProvenanceAsync(
        Guid courseId,
        Guid authorId,
        CancellationToken ct
    );
    Task<TeacherCourseScopeView?> ReadAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    );
    Task<TeacherCourseScope?> LoadAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    );
    void Add(TeacherCourseScope scope);
    Task<TeacherOffering?> LoadOfferingAsync(
        Guid teacherId,
        Guid courseId,
        CancellationToken ct
    );
    Task<IReadOnlyList<TeacherCourseChoice>> ReadGuidanceCoursesAsync(
        Guid teacherId,
        CancellationToken ct
    );
}
