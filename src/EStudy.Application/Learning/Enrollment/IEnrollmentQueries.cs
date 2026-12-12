using EStudy.Application.Content;

namespace EStudy.Application.Learning;

public interface IEnrollmentQueries
{
    Task<IReadOnlyList<EnrollmentDto>> ListAsync(
        Guid userId,
        CancellationToken ct
    );
    Task<EnrollmentDto?> GetForVersionAsync(
        Guid userId,
        Guid courseVersionId,
        CancellationToken ct
    );
    Task<EnrollmentDto?> GetForCourseAsync(
        Guid userId,
        Guid courseId,
        CancellationToken ct
    );
    Task<CoursePreview?> GetOutlineAsync(
        Guid courseVersionId,
        CancellationToken ct
    );
}
