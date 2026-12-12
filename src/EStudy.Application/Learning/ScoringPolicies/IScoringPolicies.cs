namespace EStudy.Application.Learning;

public interface IScoringPolicies
{
    Task<ScoringPolicyPage> ListAsync(int page, CancellationToken ct);
    Task<ScoringPolicyView> ChangeAsync(
        string operation,
        Guid? id,
        ScoringPolicyCommand command,
        CancellationToken ct
    );
}
