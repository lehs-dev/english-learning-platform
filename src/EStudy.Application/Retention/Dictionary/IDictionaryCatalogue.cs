namespace EStudy.Application.Retention;

// Implementations must expose only rights-approved, non-retired senses; apply
// language/prefix, stable order (normalized term, sense key, ID) and take in storage.
public interface IDictionaryCatalogue
{
    Task<IReadOnlyList<DictionarySense>> SearchAsync(
        string languageCode,
        string normalizedPrefix,
        int take,
        CancellationToken ct
    );
    Task<DictionarySense?> FindAsync(Guid entryId, CancellationToken ct);
}
