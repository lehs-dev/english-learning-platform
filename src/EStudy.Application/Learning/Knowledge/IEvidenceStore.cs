using EStudy.Domain.Learning.Knowledge;

namespace EStudy.Application.Learning.Knowledge;

public interface IEvidenceStore
{
    Task<long?> OpenTestAsync(Guid owner, CancellationToken ct);
    Task<List<ResultEntry>> DetailsAsync(
        Guid owner,
        long unit,
        CancellationToken ct
    );
    Task<long?> ReviewUnitAsync(long review, CancellationToken ct);
    Task AppendAsync(
        Guid owner,
        long unit,
        string skill,
        string outcome,
        DateTime utc,
        DateOnly date,
        long? attempt,
        long? version,
        long? block,
        long? review,
        CancellationToken ct
    );
    Task<List<KnowledgeFact>> HistoryAsync(
        Guid owner,
        long unit,
        string skill,
        CancellationToken ct
    );
    Task StoreAsync(
        Guid owner,
        long unit,
        string skill,
        KnowledgeProgress progress,
        CancellationToken ct
    );
    Task<List<KnowledgeSummary>> SummariesAsync(
        Guid owner,
        CancellationToken ct
    );
}
