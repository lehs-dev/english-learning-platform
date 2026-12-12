using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

// Each ID denotes one canonical sense, not a spelling shared by several senses.
public sealed record DictionarySense(Guid EntryId, string LanguageCode, string DisplayTerm, string NormalizedTerm,
    string SenseKey, string Meaning, string? PartOfSpeech, string? Ipa, string? Example,
    string Source, string LicenseCode, string Attribution, string LicenseEvidence, DictionaryAudio? Audio);
public sealed record DictionaryAudio(string Path, string Accent, string Source, string Attribution, string LicenseCode, string LicenseEvidence);
// Evidence references can be internal documents; do not serialize them to the client.
public sealed record DictionarySenseDto(Guid Id, string LanguageCode, string SenseKey, string DisplayTerm,
    string Meaning, string? PartOfSpeech, string? Ipa, string? Example, string Source, string LicenseCode,
    string Attribution, string? AudioUrl, string? AudioAccent, string? AudioSource, string? AudioLicenseCode,
    string? AudioAttribution);
public sealed record DictionaryPage(Guid AccountId, IReadOnlyList<DictionarySenseDto> Items, bool HasMore);

// Implementations must expose only rights-approved, non-retired senses; apply
// language/prefix, stable order (normalized term, sense key, ID) and take in storage.
public interface IDictionaryCatalogue
{
    Task<IReadOnlyList<DictionarySense>> SearchAsync(string languageCode, string normalizedPrefix, int take, CancellationToken ct);
    Task<DictionarySense?> FindAsync(Guid entryId, CancellationToken ct);
}

// Explicit adapter failure; cancellation and programming faults are not converted.
public sealed class DictionaryUnavailableException : Exception { }

public static class DictionaryQuery
{
    public const int MaxLength = 200;
    public const int MaxLimit = 50;

    public static string Normalize(string? query)
    {
        if (string.IsNullOrWhiteSpace(query) || query.Length > MaxLength || query.Any(char.IsControl))
            throw Invalid();
        try
        {
            return VocabularyEntry.NormalizeTerm(query);
        }
        catch (DomainException) { throw Invalid(); }
    }

    private static UseCaseException Invalid() =>
        new(400, "dictionary.invalid_query", "Enter a supported word or phrase (1–200 characters).");
}

public sealed class DictionaryUseCases(IDictionaryCatalogue catalogue, LearnerOnboarding onboarding)
{
    public async Task<DictionaryPage> SearchAsync(Actor actor, string? query, int limit, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var normalized = DictionaryQuery.Normalize(query);
        if (limit is < 1 or > DictionaryQuery.MaxLimit)
            throw new UseCaseException(400, "dictionary.invalid_limit", "Choose a limit between 1 and 50.");

        var rows = await ReadAsync(() => catalogue.SearchAsync("en", normalized, limit + 1, ct));
        if (rows.Count > limit + 1 || rows.Select(x => x.EntryId).Distinct().Count() != rows.Count ||
            rows.Any(x => x.LanguageCode != "en" || !x.NormalizedTerm.StartsWith(normalized, StringComparison.Ordinal)))
            throw Unavailable();

        var approved = rows.Select(Validate).ToArray();
        return new(actor.Id, approved.Take(limit).ToArray(), rows.Count > limit);
    }

    public async Task<DictionarySenseDto> DetailAsync(Actor actor, Guid entryId, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (entryId == Guid.Empty)
            throw new UseCaseException(400, "dictionary.invalid_entry", "Choose a valid entry.");
        var row = await ReadAsync(() => catalogue.FindAsync(entryId, ct));
        if (row is null)
            throw new UseCaseException(404, "dictionary.not_found", "Entry not found.");
        if (row.EntryId != entryId || row.LanguageCode != "en")
            throw Unavailable();
        return Validate(row);
    }

    private static DictionarySenseDto Validate(DictionarySense row)
    {
        // Metadata is a defensive requirement, not proof of approval. The adapter
        // may be enabled only after source and media rights are reviewed under P-14.
        if (row.EntryId == Guid.Empty || string.IsNullOrWhiteSpace(row.SenseKey) ||
            string.IsNullOrWhiteSpace(row.DisplayTerm) || string.IsNullOrWhiteSpace(row.Meaning) ||
            string.IsNullOrWhiteSpace(row.Source) || string.IsNullOrWhiteSpace(row.LicenseCode) ||
            string.IsNullOrWhiteSpace(row.Attribution) || string.IsNullOrWhiteSpace(row.LicenseEvidence))
            throw Unavailable();

        // Only opaque, same-origin audio asset paths from a trusted adapter. No
        // provider URLs, query strings, redirects or arbitrary path traversal.
        if (row.Audio is { } audio &&
            (!audio.Path.StartsWith("/api/v1/media/", StringComparison.Ordinal) ||
             !Guid.TryParseExact(audio.Path["/api/v1/media/".Length..], "D", out var asset) ||
             asset == Guid.Empty ||
             string.IsNullOrWhiteSpace(audio.Accent) || string.IsNullOrWhiteSpace(audio.Source) ||
             string.IsNullOrWhiteSpace(audio.Attribution) ||
             string.IsNullOrWhiteSpace(audio.LicenseCode) || string.IsNullOrWhiteSpace(audio.LicenseEvidence)))
            row = row with { Audio = null };

        return new(row.EntryId, row.LanguageCode, row.SenseKey, row.DisplayTerm,
            row.Meaning, row.PartOfSpeech, row.Ipa, row.Example, row.Source, row.LicenseCode, row.Attribution,
            row.Audio?.Path, row.Audio?.Accent, row.Audio?.Source, row.Audio?.LicenseCode, row.Audio?.Attribution);
    }

    private static async Task<T> ReadAsync<T>(Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (DictionaryUnavailableException) { throw Unavailable(); }
    }

    private static UseCaseException Unavailable() =>
        new(503, "dictionary.unavailable", "Dictionary source is unavailable.");
}
