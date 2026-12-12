namespace EStudy.Infrastructure.Identity;

internal interface IGovernanceProofSource
{
    Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct);
}
