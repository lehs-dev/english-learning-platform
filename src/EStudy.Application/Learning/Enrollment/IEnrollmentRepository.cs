using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface IEnrollmentRepository
{
    Task<Enrollment?> FindAsync(
        Guid userId,
        Guid courseVersionId,
        CancellationToken ct
    );
    Task<Enrollment?> FindByIdAsync(Guid enrollmentId, CancellationToken ct);
    void Add(Enrollment enrollment);
}
