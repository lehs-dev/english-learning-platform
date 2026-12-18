namespace EStudy.Application.Learning.Knowledge;

public interface IKnowledgeStore
{
    Task<List<KnowledgeSource>> SourcesAsync(
        string term,
        string kind,
        CancellationToken ct
    );
    Task<List<KnowledgeUnit>> UnitsAsync(CancellationToken ct);
    Task<bool> SourceValidAsync(
        string kind,
        long? source,
        CancellationToken ct
    );
    Task<long> InsertAsync(
        string kind,
        string label,
        long? source,
        long? requires,
        CancellationToken ct
    );
    Task<List<KnowledgeLink>> LinksAsync(long version, CancellationToken ct);
    Task<byte[]> SaveAsync(
        long version,
        KnowledgeLink link,
        CancellationToken ct
    );
}
