namespace EStudy.Application.Catalog;

public interface IVocabularyQueries
{
    Task<List<VocabularyBatchSummary>> RecentAsync(CancellationToken ct);
    IReadOnlyList<ImportLine> Parse(Stream file);
    Task<long> InsertAsync(
        string collection,
        IReadOnlyList<ImportLine> lines,
        CancellationToken ct
    );
    Task<List<ImportedWord>> LoadAsync(long? batch, CancellationToken ct);
    Task<Dictionary<long, ImportMatch>> MatchesAsync(
        long batch,
        CancellationToken ct
    );
    Task InsertApprovedAsync(
        Guid actor,
        long batch,
        long topic,
        IReadOnlyList<ImportedWord> items,
        CancellationToken ct
    );
    Task<ImportedWord?> RowAsync(long batch, long row, CancellationToken ct);
    Task MatchAsync(long row, long word, byte[] stamp, CancellationToken ct);
    Task DecideAsync(
        long row,
        long? word,
        string level,
        long[] topics,
        byte[] stamp,
        CancellationToken ct
    );
    Task SaveAsync(long id, VocabularyLink[] links, CancellationToken ct);
    Task<VocabularyLink[]> LinksAsync(long id, CancellationToken ct);
    Task<HashSet<long>> CompletedAsync(
        Guid actor,
        long id,
        CancellationToken ct
    );
}
