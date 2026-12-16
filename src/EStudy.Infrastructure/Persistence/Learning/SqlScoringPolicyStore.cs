using EStudy.Application.Learning;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlScoringPolicyStore(StudyDbContext database)
    : IScoringPolicyStore
{
    public Task<ScoringPolicyVersion> ReadActiveAsync(CancellationToken ct) =>
        database
            .Set<ScoringPolicyVersion>()
            .AsNoTracking()
            .SingleAsync(
                policy => policy.Status == ScoringPolicyStatus.Active,
                ct
            );

    public async Task<IReadOnlyList<ScoringPolicyVersion>> ReadPageAsync(
        int page,
        int pageSize,
        CancellationToken ct
    ) =>
        await database
            .Set<ScoringPolicyVersion>()
            .AsNoTracking()
            .OrderByDescending(policy => policy.VersionNumber)
            .Skip((page - 1) * pageSize)
            .Take(pageSize + 1)
            .ToListAsync(ct);

    public Task AcquireWriteAsync(CancellationToken ct) =>
        ScoringPolicyLock.AcquireAsync(database, true, ct);

    public Task<int> MaximumVersionNumberAsync(CancellationToken ct) =>
        database
            .Set<ScoringPolicyVersion>()
            .MaxAsync(policy => policy.VersionNumber, ct);

    public Task<ScoringPolicyVersion?> LoadAsync(
        Guid? policyId,
        CancellationToken ct
    ) =>
        database
            .Set<ScoringPolicyVersion>()
            .SingleOrDefaultAsync(policy => policy.Id == policyId, ct);

    public Task<ScoringPolicyVersion> LoadActiveAsync(CancellationToken ct) =>
        database
            .Set<ScoringPolicyVersion>()
            .SingleAsync(
                policy => policy.Status == ScoringPolicyStatus.Active,
                ct
            );

    public void Add(ScoringPolicyVersion policy) =>
        database.Set<ScoringPolicyVersion>().Add(policy);

    public void AddAudit(ScoringPolicyAudit audit) =>
        database
            .Set<GovernanceAuditLog>()
            .Add(
                new(
                    audit.ActorId,
                    "policy.scoring." + audit.Operation,
                    "PolicyVersion",
                    audit.Policy.Id,
                    audit.At,
                    audit.Policy.Revision,
                    new
                    {
                        audit.Policy.VersionNumber,
                        expectedRevision = audit.PreviousRevision,
                        previousActiveId = audit.PreviousActiveId,
                        audit.Policy.PassThreshold,
                        audit.Reason,
                    }
                )
            );

    public async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await database.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw ScoringPolicyErrors.Stale();
        }
    }
}
