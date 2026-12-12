using System.Text.Json;
using System.Text.RegularExpressions;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class AcademicVocabulary(
    StudyDbContext db,
    AcademicCatalog authored,
    AcademicMaterials materials
)
{
    internal const string Source = "EStudy V6.2 · Học liệu từ vựng";
    private const string Attribution = "Nội dung tự biên soạn cho EStudy";
    private const string Evidence =
        "Học liệu EStudy trong docs/estudy-demo-v6.2 và AcademicDemo/catalog.json";
    private const string PrimarySense = "v62-primary";
    internal const string ManagedSense = "academic-cms-v1";
    private Task<Word[]>? snapshot;

    public async Task<IReadOnlyList<Word>> DictionaryAsync(
        string? query,
        string? language,
        CancellationToken ct
    ) => AcademicCatalog.Dictionary(await WordsAsync(ct), query, language);

    public async Task<object> PageAsync(
        string? bank,
        string? level,
        string? topic,
        string? query,
        string? language,
        int page,
        CancellationToken ct
    )
    {
        const int pageSize = 20;
        var words = await WordsAsync(ct);
        var group = InBank(words, bank);
        var filtered = AcademicCatalog.Dictionary(
            group
                .Where(word =>
                    (level is null || HasLevel(word, level))
                    && (topic is null || word.Topic == topic)
                )
                .ToArray(),
            query,
            language
        );
        var pages = Math.Max(1, (filtered.Count + pageSize - 1) / pageSize);
        var current = Math.Clamp(page, 1, pages);
        return new
        {
            total = words.Length,
            bankTotal = group.Count(),
            count = filtered.Count,
            page = current,
            pages,
            items = filtered.Skip((current - 1) * pageSize).Take(pageSize),
            suggestions = filtered.Count == 0
            && language != "vi"
            && bank is null
                ? Nearby(words, query)
                : [],
        };
    }

    private static Word[] Nearby(Word[] words, string? query)
    {
        var key = SearchKey(query ?? "");
        if (key.Length is < 3 or > 32)
            return [];
        var max = Math.Min(2, key.Length / 3);
        var row = new int[key.Length + 1];
        int Distance(string term)
        {
            for (var column = 0; column < row.Length; column++)
                row[column] = column;
            for (var index = 0; index < term.Length; index++)
            {
                var diagonal = row[0];
                row[0] = index + 1;
                for (var column = 1; column < row.Length; column++)
                {
                    var old = row[column];
                    row[column] = Math.Min(
                        Math.Min(row[column - 1] + 1, old + 1),
                        diagonal + (term[index] == key[column - 1] ? 0 : 1)
                    );
                    diagonal = old;
                }
            }
            return row[^1];
        }
        return words
            .Select(word => (Word: word, Term: SearchKey(word.En)))
            .Where(item => Math.Abs(item.Term.Length - key.Length) <= max)
            .Select(item => (item.Word, Distance: Distance(item.Term)))
            .Where(item => item.Distance <= max)
            .OrderBy(item => item.Distance)
            .ThenBy(item => item.Word.En, StringComparer.Ordinal)
            .Take(5)
            .Select(item => item.Word)
            .ToArray();
    }

    internal static bool HasLevel(Word word, string level) =>
        (word.Levels ?? []).Contains(level, StringComparer.Ordinal)
        || word.Level == level;

    internal static IEnumerable<Word> InBank(
        IEnumerable<Word> words,
        string? bank
    ) =>
        bank switch
        {
            null or "" => words,
            "cot-loi" or "oxford-3000" => words.Where(word =>
                HasLevel(word, "A1")
                || HasLevel(word, "A2")
                || HasLevel(word, "B1")
            ),
            "nang-cao" => words.Where(word =>
                HasLevel(word, "B2") || HasLevel(word, "C1")
            ),
            "oxford-5000" => words.Where(word =>
                HasLevel(word, "B2")
                || HasLevel(word, "C1")
                || HasLevel(word, "C2")
            ),
            _ when Regex.IsMatch(
                    bank,
                    @"^(ielts|toeic|mo-rong)-(a1|a2|b1|b2|c1|c2)$"
                ) => words.Where(word =>
                HasLevel(
                    word,
                    bank[(bank.LastIndexOf('-') + 1)..].ToUpperInvariant()
                )
            ),
            _ when bank.StartsWith("chu-de-", StringComparison.Ordinal) =>
                words.Where(word =>
                    "chu-de-" + SearchKey(word.Topic ?? "").Replace(' ', '-')
                    == bank
                ),
            _ => [],
        };

    internal Task<Word[]> WordsAsync(CancellationToken ct) =>
        snapshot ??= materials.WordsAsync(ct);

    internal static async Task<Word[]> ReadOriginalWordsAsync(
        StudyDbContext db,
        AcademicCatalog authored,
        CancellationToken ct
    )
    {
        var entries = await AuthoredVocabulary
            .Active(db, includeAcademic: true, includeArchived: true)
            .Where(entry =>
                entry.LanguageCode == "en" && entry.SenseKey != ManagedSense
            )
            .OrderBy(entry => entry.NormalizedTerm)
            .ThenBy(entry => entry.SenseKey)
            .ThenBy(entry => entry.Id)
            .ToArrayAsync(ct);
        var memberships = await (
            from member in db.Set<VocabularyGroupEntryRow>().AsNoTracking()
            join wordGroup in db.Set<VocabularyGroupRow>().AsNoTracking()
                on member.GroupId equals wordGroup.Id
            join collection in db.Set<VocabularyCollectionRow>().AsNoTracking()
                on wordGroup.CollectionId equals collection.Id
            where collection.IsPublished
            select new { member.EntryId, wordGroup.Level }
        ).ToArrayAsync(ct);
        var levels = memberships.ToLookup(
            member => member.EntryId,
            member => member.Level
        );
        var result = new List<Word>();
        foreach (
            var group in entries.GroupBy(
                entry => entry.NormalizedTerm,
                StringComparer.OrdinalIgnoreCase
            )
        )
        {
            var word = authored.WordsByTerm.GetValueOrDefault(group.Key);
            var original = group
                .Where(entry => entry.Source != WorkbookSource)
                .ToArray();
            var first = original.FirstOrDefault(entry =>
                entry.SenseKey == PrimarySense
            )
                ?? original.FirstOrDefault(entry =>
                    entry.PartOfSpeech == word?.Type
                )
                ?? original.FirstOrDefault()
                ?? group
                    .OrderBy(
                        entry =>
                            Workbook.Value.GetValueOrDefault(entry.Id)?.Level,
                        StringComparer.Ordinal
                    )
                    .First();
            var senses = group
                .Select(entry =>
                {
                    var workbook = Workbook.Value.GetValueOrDefault(entry.Id);
                    return new Sense(
                        entry.Id.ToString("D"),
                        entry.Meaning,
                        entry.PartOfSpeech,
                        entry.Example,
                        null,
                        workbook?.Level,
                        workbook?.Context,
                        workbook?.IpaUS
                    );
                })
                .ToArray();
            var wordLevels = senses
                .Select(sense => sense.Level)
                .Concat(
                    original
                        .SelectMany(entry => levels[entry.Id])
                        .Select(level => level.ToString())
                )
                .Append(word?.Level)
                .OfType<string>()
                .Distinct()
                .Order(StringComparer.Ordinal)
                .ToArray();
            var usPronunciation = senses
                .FirstOrDefault(sense => sense.IpaUS is not null)
                ?.IpaUS;
            if (word is not null)
            {
                result.Add(
                    word with
                    {
                        Vi = first.Meaning,
                        Ipa = first.Ipa ?? word.Ipa,
                        Example = first.Example ?? word.Example,
                        IpaUS = word.IpaUS ?? usPronunciation,
                        Levels = wordLevels,
                        Trans =
                            first.Example is null
                            || first.Example == word.Example
                                ? word.Trans
                                : null,
                        EntryId = first.Id,
                        Source = first.Source,
                        Attribution = first.Attribution,
                        Senses = (word.Senses ?? [])
                            .Concat(senses)
                            .DistinctBy(item =>
                                (SearchKey(item.Vi), item.Type, item.Context)
                            )
                            .ToArray(),
                    }
                );
                continue;
            }
            var firstWorkbook = Workbook.Value.GetValueOrDefault(first.Id);
            result.Add(
                new Word(
                    "sql-" + first.Id.ToString("N"),
                    first.DisplayTerm,
                    first.Meaning,
                    firstWorkbook is null ? first.Ipa : null,
                    firstWorkbook?.IpaUS ?? usPronunciation,
                    first.PartOfSpeech,
                    first.Example,
                    null,
                    null,
                    firstWorkbook?.Level ?? wordLevels.FirstOrDefault(),
                    null,
                    null,
                    null,
                    senses,
                    false,
                    false,
                    first.Id,
                    first.Source,
                    first.Attribution,
                    wordLevels
                )
            );
        }
        return result.ToArray();
    }

    internal static StudyItem PracticeItem(
        Word word,
        IReadOnlyList<Word> words,
        string mode
    )
    {
        var type = mode switch
        {
            "flash" => "confirm",
            "meaning" => "choice",
            "spell" => "text",
            "review" => "rating",
            _ => throw AcademicStudy.Invalid("Chế độ từ vựng chưa hợp lệ."),
        };
        string[]? options = null;
        if (mode == "meaning")
        {
            var ownMeanings = (word.Senses ?? [])
                .Select(sense => SearchKey(sense.Vi))
                .Append(SearchKey(word.Vi))
                .ToHashSet();
            var distractors = words
                .Where(other => other.Id != word.Id && other.Type == word.Type)
                .Concat(
                    words.Where(other =>
                        other.Id != word.Id && other.Type != word.Type
                    )
                )
                .Select(other => other.Vi)
                .Where(meaning => !ownMeanings.Contains(SearchKey(meaning)))
                .DistinctBy(SearchKey)
                .Take(3);
            options = distractors
                .Append(word.Vi)
                .OrderBy(meaning =>
                    AcademicBootstrap.Stable(
                        $"vocab-choice:{word.Id}:{meaning}"
                    )
                )
                .ToArray();
        }
        return new(
            word.Id,
            type,
            mode == "spell" ? word.Vi : word.En,
            options,
            mode == "meaning" ? word.Vi : null,
            mode == "spell" ? [word.En] : null,
            word.En,
            word.En + " — " + word.Vi,
            word.Example,
            word.Trans ?? word.Vi,
            null,
            false,
            word.En,
            word.Vi,
            word.Ipa,
            false
        );
    }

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
                    && entry.Source == LocalDemoVocabulary.Source
                )
            )
                Add(PrimarySense, word.Vi, word.Type, word.Example);
            foreach (var sense in word.Senses ?? [])
            {
                if (
                    string.IsNullOrWhiteSpace(sense.Vi)
                    || SearchKey(sense.Vi) == SearchKey(word.Vi)
                )
                    continue;
                Add(
                    "v62-"
                        + AcademicBootstrap
                            .Stable("sense:" + word.Id + ":" + sense.Vi)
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
                            AcademicBootstrap.Stable(word.Id + ":" + key),
                            "en",
                            key,
                            word.En,
                            meaning,
                            Source,
                            LocalDemoVocabulary.LicenseCode,
                            Attribution,
                            Evidence,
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

    internal const string WorkbookSource =
        "Oxford 5000 A1–C1 · Excel DRAFT do chủ dự án cung cấp";
    internal const string WorkbookLicense = "OwnerProvided-LocalAcademicDemo";
    private const string WorkbookAttribution =
        "Oxford 5000 (danh sách từ); nghĩa tiếng Việt và IPA theo tệp Excel đã cung cấp";
    private const string WorkbookEvidence =
        "Oxford-5000-A1-C1.DRAFT.xlsx, sheet Oxford 5000, SHA-256 94413b8b67649e7633cb8ce45f8408fe3d1de9b162b8d42ccba462547f63162e. Local academic demo input.";
    private static readonly Lazy<
        IReadOnlyDictionary<Guid, WorkbookWord>
    > Workbook = new(() =>
    {
        using var stream =
            typeof(AcademicVocabulary).Assembly.GetManifestResourceStream(
                "EStudy.Infrastructure.AcademicDemo.oxford-vocabulary.json"
            )
            ?? throw new InvalidOperationException(
                "Missing bundled Excel vocabulary."
            );
        var rows = JsonSerializer.Deserialize<WorkbookWord[]>(
            stream,
            AcademicCatalog.Json
        )
            ?? throw new InvalidOperationException(
                "Invalid bundled Excel vocabulary."
            );
        return rows.ToDictionary(row => row.EntryId);
    });

    private void StageWorkbook(HashSet<Guid> existingIds)
    {
        foreach (var (id, word) in Workbook.Value)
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
                    WorkbookSource,
                    WorkbookLicense,
                    WorkbookAttribution,
                    WorkbookEvidence,
                    Guid.NewGuid(),
                    word.IpaUS,
                    word.Part
                )
            );
        }
    }
}
