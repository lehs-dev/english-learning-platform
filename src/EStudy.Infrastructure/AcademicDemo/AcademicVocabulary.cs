using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicVocabulary(StudyDbContext db, AcademicCatalog authored, AcademicMaterials materials)
{
    internal const string Source = "EStudy V6.2 · Học liệu từ vựng";
    private const string Attribution = "Nội dung tự biên soạn cho EStudy";
    private const string Evidence = "Học liệu EStudy trong docs/estudy-demo-v6.2 và AcademicDemo/catalog.json";
    private const string PrimarySense = "v62-primary";
    internal const string ManagedSense = "academic-cms-v1";
    private Task<Word[]>? snapshot;

    public async Task<IReadOnlyList<Word>> DictionaryAsync(string? query, string? language, CancellationToken ct) =>
        AcademicCatalog.Dictionary(await WordsAsync(ct), query, language);

    internal Task<Word[]> WordsAsync(CancellationToken ct) => snapshot ??= materials.WordsAsync(ct);

    internal static async Task<Word[]> ReadOriginalWordsAsync(StudyDbContext db, AcademicCatalog authored, CancellationToken ct)
    {
        var entries = await AuthoredVocabulary.Active(db, includeAcademic: true, includeArchived: true)
            .Where(entry => entry.LanguageCode == "en" && entry.SenseKey != ManagedSense)
            .OrderBy(entry => entry.NormalizedTerm).ThenBy(entry => entry.SenseKey).ThenBy(entry => entry.Id).ToArrayAsync(ct);
        var memberships = await (from member in db.Set<VocabularyGroupEntryRow>().AsNoTracking()
                                 join wordGroup in db.Set<VocabularyGroupRow>().AsNoTracking() on member.GroupId equals wordGroup.Id
                                 join collection in db.Set<VocabularyCollectionRow>().AsNoTracking() on wordGroup.CollectionId equals collection.Id
                                 where collection.IsPublished
                                 select new { member.EntryId, wordGroup.Level }).ToArrayAsync(ct);
        var levels = memberships.ToLookup(member => member.EntryId, member => member.Level);
        var result = new List<Word>();
        foreach (var group in entries.GroupBy(entry => entry.NormalizedTerm, StringComparer.OrdinalIgnoreCase))
        {
            var word = authored.WordsByTerm.GetValueOrDefault(group.Key);
            var first = group.FirstOrDefault(entry => entry.SenseKey == PrimarySense) ??
                group.FirstOrDefault(entry => entry.PartOfSpeech == word?.Type) ?? group.First();
            var senses = group.Skip(1).Any() ? group.Select(entry => new Sense(entry.Id.ToString("D"), entry.Meaning,
                entry.PartOfSpeech, entry.Example, null)).ToArray() : null;
            if (word is not null)
            {
                result.Add(word with { Vi = first.Meaning, Ipa = first.Ipa ?? word.Ipa, Example = first.Example ?? word.Example,
                    Trans = first.Example is null || first.Example == word.Example ? word.Trans : null,
                    EntryId = first.Id, Source = first.Source, Attribution = first.Attribution,
                    Senses = (word.Senses ?? []).Concat(senses ?? []).DistinctBy(item => SearchKey(item.Vi ?? "")).ToArray() });
                continue;
            }
            var level = group.SelectMany(entry => levels[entry.Id]).Select(value => (EStudy.Domain.Content.ProficiencyLevel?)value).Min();
            result.Add(new Word("sql-" + first.Id.ToString("N"), first.DisplayTerm, first.Meaning, first.Ipa, null,
                first.PartOfSpeech, first.Example, null, null, level?.ToString(), null, null, null, senses, false, false,
                first.Id, first.Source, first.Attribution));
        }
        return result.ToArray();
    }

    internal static Item PracticeItem(Word word, IReadOnlyList<Word> words, string mode)
    {
        var type = mode switch { "flash" => "confirm", "meaning" => "choice", "spell" => "text", "review" => "rating",
            _ => throw AcademicStudy.Invalid("Chế độ từ vựng chưa hợp lệ.") };
        string[]? options = null;
        if (mode == "meaning")
        {
            var distractors = words.Where(other => other.Id != word.Id && SearchKey(other.Vi) != SearchKey(word.Vi))
                .Select(other => other.Vi).Distinct().Take(3);
            options = distractors.Append(word.Vi).Order(StringComparer.Ordinal).ToArray();
        }
        return new(word.Id, type, mode == "spell" ? word.Vi : word.En, options, mode == "meaning" ? word.Vi : null,
            mode == "spell" ? [word.En] : null, word.En, word.En + " — " + word.Vi, word.Example, word.Trans ?? word.Vi,
            null, false, word.En, word.Vi, word.Ipa, false);
    }

    internal async Task SeedAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'EStudy:DemoVocabulary', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not lock the demo vocabulary catalogue.', 1;
            """, ct);
        var stored = await db.Set<VocabularyEntry>().AsNoTracking().Where(entry => entry.LanguageCode == "en")
            .Select(entry => new { entry.NormalizedTerm, entry.SenseKey, entry.PartOfSpeech, entry.Source }).ToArrayAsync(ct);
        var existing = stored.Select(entry => (entry.NormalizedTerm, entry.SenseKey)).ToHashSet();
        foreach (var word in authored.Words.Values)
        {
            var normalized = VocabularyEntry.NormalizeTerm(word.En);
            if (!stored.Any(entry => entry.NormalizedTerm == normalized && entry.PartOfSpeech == word.Type &&
                entry.Source == LocalDemoVocabulary.Source))
                Add(PrimarySense, word.Vi, word.Type, word.Example);
            foreach (var sense in word.Senses ?? [])
            {
                if (string.IsNullOrWhiteSpace(sense.Vi) || SearchKey(sense.Vi) == SearchKey(word.Vi)) continue;
                Add("v62-" + AcademicBootstrap.Stable("sense:" + word.Id + ":" + sense.Vi).ToString("N"),
                    sense.Vi, sense.Type, sense.Example);
            }

            void Add(string key, string meaning, string? part, string? example)
            {
                if (!existing.Add((normalized, key))) return;
                db.Set<VocabularyEntry>().Add(VocabularyEntry.Create(AcademicBootstrap.Stable(word.Id + ":" + key),
                    "en", key, word.En, meaning, Source, LocalDemoVocabulary.LicenseCode, Attribution, Evidence, Guid.NewGuid(),
                    word.Ipa, part, example));
            }
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
