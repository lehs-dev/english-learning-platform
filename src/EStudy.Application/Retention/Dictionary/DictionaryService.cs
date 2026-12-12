using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.Retention;

public sealed class DictionaryService(
    IDictionaryCatalogue catalogue,
    LearnerOnboardingService onboarding
)
{
    public async Task<DictionaryPage> SearchAsync(
        Actor actor,
        string? query,
        int limit,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        var normalized = DictionaryQuery.Normalize(query);
        if (limit is < 1 or > DictionaryQuery.MaxLimit)
            throw new UseCaseException(
                400,
                "dictionary.invalid_limit",
                "Choose a limit between 1 and 50."
            );

        var rows = await ReadAsync(() =>
            catalogue.SearchAsync("en", normalized, limit + 1, ct)
        );
        if (
            rows.Count > limit + 1
            || rows.Select(x => x.EntryId).Distinct().Count() != rows.Count
            || rows.Any(x =>
                x.LanguageCode != "en"
                || !x.NormalizedTerm.StartsWith(
                    normalized,
                    StringComparison.Ordinal
                )
            )
        )
            throw Unavailable();

        var approved = rows.Select(Validate).ToArray();
        return new(
            actor.Id,
            approved.Take(limit).ToArray(),
            rows.Count > limit
        );
    }

    public async Task<DictionarySenseDto> DetailAsync(
        Actor actor,
        Guid entryId,
        CancellationToken ct
    )
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (entryId == Guid.Empty)
            throw new UseCaseException(
                400,
                "dictionary.invalid_entry",
                "Choose a valid entry."
            );
        var row = await ReadAsync(() => catalogue.FindAsync(entryId, ct));
        if (row is null)
            throw new UseCaseException(
                404,
                "dictionary.not_found",
                "Entry not found."
            );
        if (row.EntryId != entryId || row.LanguageCode != "en")
            throw Unavailable();
        return Validate(row);
    }

    private static DictionarySenseDto Validate(DictionarySense row)
    {
        // Metadata is a defensive requirement, not proof of approval. The adapter
        // may be enabled only after source and media rights are reviewed under P-14.
        if (
            row.EntryId == Guid.Empty
            || string.IsNullOrWhiteSpace(row.SenseKey)
            || string.IsNullOrWhiteSpace(row.DisplayTerm)
            || string.IsNullOrWhiteSpace(row.Meaning)
            || string.IsNullOrWhiteSpace(row.Source)
            || string.IsNullOrWhiteSpace(row.LicenseCode)
            || string.IsNullOrWhiteSpace(row.Attribution)
            || string.IsNullOrWhiteSpace(row.LicenseEvidence)
        )
            throw Unavailable();

        // Only opaque, same-origin audio asset paths from a trusted adapter. No
        // provider URLs, query strings, redirects or arbitrary path traversal.
        if (
            row.Audio is { } audio
            && (
                !audio.Path.StartsWith(
                    "/api/v1/media/",
                    StringComparison.Ordinal
                )
                || !Guid.TryParseExact(
                    audio.Path["/api/v1/media/".Length..],
                    "D",
                    out var asset
                )
                || asset == Guid.Empty
                || string.IsNullOrWhiteSpace(audio.Accent)
                || string.IsNullOrWhiteSpace(audio.Source)
                || string.IsNullOrWhiteSpace(audio.Attribution)
                || string.IsNullOrWhiteSpace(audio.LicenseCode)
                || string.IsNullOrWhiteSpace(audio.LicenseEvidence)
            )
        )
            row = row with { Audio = null };

        return new(
            row.EntryId,
            row.LanguageCode,
            row.SenseKey,
            row.DisplayTerm,
            row.Meaning,
            row.PartOfSpeech,
            row.Ipa,
            row.Example,
            row.Source,
            row.LicenseCode,
            row.Attribution,
            row.Audio?.Path,
            row.Audio?.Accent,
            row.Audio?.Source,
            row.Audio?.LicenseCode,
            row.Audio?.Attribution
        );
    }

    private static async Task<T> ReadAsync<T>(Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (DictionaryUnavailableException)
        {
            throw Unavailable();
        }
    }

    private static UseCaseException Unavailable() =>
        new(503, "dictionary.unavailable", "Dictionary source is unavailable.");
}
