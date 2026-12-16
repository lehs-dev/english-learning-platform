using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention.Library;
using EStudy.Infrastructure.SelfStudy.Catalog;
using Microsoft.EntityFrameworkCore;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;

namespace EStudy.Infrastructure.Development.Seeding;

internal sealed class DemoVocabularyLibrarySeed(
    StudyDbContext db,
    EmbeddedStudyCatalog authored
)
{
    internal async Task SeedAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync(
            """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'EStudy:DemoVocabulary', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not lock the demo vocabulary catalogue.', 1;
            """,
            ct
        );
        var stored = await db.Set<VocabularyEntry>()
            .AsNoTracking()
            .Where(entry => entry.LanguageCode == "en")
            .Select(entry => new
            {
                entry.Id,
                entry.NormalizedTerm,
                entry.SenseKey,
                entry.PartOfSpeech,
                entry.Source,
            })
            .ToArrayAsync(ct);
        var existing = stored
            .Select(entry => (entry.NormalizedTerm, entry.SenseKey))
            .ToHashSet();
        foreach (var word in authored.Words.Values)
        {
            var normalized = VocabularyEntry.NormalizeTerm(word.En);
            if (
                !stored.Any(entry =>
                    entry.NormalizedTerm == normalized
                    && entry.PartOfSpeech == word.Type
                    && entry.Source == VocabularySourceMetadata.LegacySource
                )
            )
                Add(
                    VocabularySourceMetadata.PrimarySenseKey,
                    word.Vi,
                    word.Type,
                    word.Example
                );
            foreach (var sense in word.Senses ?? [])
            {
                if (
                    string.IsNullOrWhiteSpace(sense.Vi)
                    || SearchKey(sense.Vi) == SearchKey(word.Vi)
                )
                    continue;
                Add(
                    "v62-"
                        + StableIdentifier
                            .Create("sense:" + word.Id + ":" + sense.Vi)
                            .ToString("N"),
                    sense.Vi,
                    sense.Type,
                    sense.Example
                );
            }

            void Add(string key, string meaning, string? part, string? example)
            {
                if (!existing.Add((normalized, key)))
                    return;
                db.Set<VocabularyEntry>()
                    .Add(
                        VocabularyEntry.Create(
                            StableIdentifier.Create(word.Id + ":" + key),
                            "en",
                            key,
                            word.En,
                            meaning,
                            new VocabularyLicense(
                                VocabularySourceMetadata.AuthoredSource,
                                VocabularySourceMetadata.AuthoredLicense,
                                VocabularySourceMetadata.AuthoredAttribution,
                                VocabularySourceMetadata.AuthoredEvidence
                            ),
                            Guid.NewGuid(),
                            word.Ipa,
                            part,
                            example
                        )
                    );
            }
        }
        StageWorkbook(stored.Select(entry => entry.Id).ToHashSet());
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private void StageWorkbook(HashSet<Guid> existingIds)
    {
        foreach (var (id, word) in EmbeddedVocabularyWorkbook.Entries)
        {
            if (!existingIds.Add(id))
                continue;
            db.Add(
                VocabularyEntry.Create(
                    id,
                    "en",
                    $"workbook-{id:N}",
                    word.Term,
                    word.Meaning,
                    new VocabularyLicense(
                        VocabularySourceMetadata.WorkbookSource,
                        VocabularySourceMetadata.WorkbookLicense,
                        VocabularySourceMetadata.WorkbookAttribution,
                        VocabularySourceMetadata.WorkbookEvidence
                    ),
                    Guid.NewGuid(),
                    word.IpaUS,
                    word.Part
                )
            );
        }
    }
}
