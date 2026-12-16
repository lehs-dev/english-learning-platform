using EStudy.Domain.Learning;

namespace EStudy.Application.Learning;

public interface IScoringPolicyStore
{
    Task<ScoringPolicyVersion> ReadActiveAsync(CancellationToken ct);
    Task<IReadOnlyList<ScoringPolicyVersion>> ReadPageAsync(
        int page,
        int pageSize,
        CancellationToken ct
    );
    Task AcquireWriteAsync(CancellationToken ct);
    Task<int> MaximumVersionNumberAsync(CancellationToken ct);
    Task<ScoringPolicyVersion?> LoadAsync(Guid? policyId, CancellationToken ct);
    Task<ScoringPolicyVersion> LoadActiveAsync(CancellationToken ct);
    void Add(ScoringPolicyVersion policy);
    void AddAudit(ScoringPolicyAudit audit);
    Task SaveAsync(CancellationToken ct);
}
