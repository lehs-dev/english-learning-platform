using EStudy.Application.Retention;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention;

internal sealed class SqlDictionaryCatalogue(StudyDbContext db) : IDictionaryCatalogue
{
    public async Task<IReadOnlyList<DictionarySense>> SearchAsync(string languageCode, string normalizedPrefix,
        int take, CancellationToken ct)
    {
        var entries = await AuthoredVocabulary.Active(db)
            .Where(entry => entry.LanguageCode == languageCode && entry.NormalizedTerm.StartsWith(normalizedPrefix))
            .OrderBy(entry => entry.NormalizedTerm).ThenBy(entry => entry.SenseKey).ThenBy(entry => entry.Id)
            .Take(take).ToListAsync(ct);
        return entries.Select(ToSense).ToArray();
    }

    public async Task<DictionarySense?> FindAsync(Guid entryId, CancellationToken ct)
    {
        var entry = await AuthoredVocabulary.Active(db)
            .SingleOrDefaultAsync(item => item.Id == entryId && item.LanguageCode == "en", ct);
        return entry is null ? null : ToSense(entry);
    }

    private static DictionarySense ToSense(VocabularyEntry entry) => new(entry.Id, entry.LanguageCode,
        entry.DisplayTerm, entry.NormalizedTerm, entry.SenseKey, entry.Meaning, entry.PartOfSpeech, entry.Ipa,
        entry.Example, entry.Source, entry.LicenseCode, entry.Attribution, entry.LicenseEvidence, Audio: null);
}
