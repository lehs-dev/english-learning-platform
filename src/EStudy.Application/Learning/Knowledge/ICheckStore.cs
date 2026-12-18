namespace EStudy.Application.Learning.Knowledge;

public interface ICheckStore
{
    Task<long?> LastPlanAsync(Guid owner, CancellationToken ct);
    Task<CheckStats> ResultsAsync(Guid owner, long plan, CancellationToken ct);
    Task<List<CheckPaper>> PapersAsync(
        Guid owner,
        long plan,
        CancellationToken ct
    );
}
