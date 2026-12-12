namespace EStudy.Application.Identity;

public interface IGovernanceProofSource
{
    Task<GovernanceSessionProof?> ReadCurrentAsync(CancellationToken ct);
}
