using EStudy.Domain.Learning;

namespace EStudy.Application.Identity;

public interface ILearningProfileRepository
{
    Task<LearningProfile?> FindAsync(Guid userId, CancellationToken ct);
    Task<bool> ExistsAsync(Guid userId, CancellationToken ct);
    Task<bool> CanUseLearnerProfileAsync(Guid userId, CancellationToken ct);
    void Add(LearningProfile profile);
}
