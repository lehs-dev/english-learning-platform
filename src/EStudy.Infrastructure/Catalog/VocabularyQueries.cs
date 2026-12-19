using System.IO.Compression;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using EStudy.Application.Catalog;
using EStudy.Application.Common;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Catalog;

internal sealed class VocabularyQueries(PlatformDbContext db)
    : IVocabularyQueries
{
    public Task<List<VocabularyBatchSummary>> RecentAsync(
        CancellationToken ct
    ) =>
        db
            .Database.SqlQueryRaw<VocabularyBatchSummary>(
                """
                SELECT TOP (20) b.Id, b.Collection, COUNT(*) AS TotalRows,
                  SUM(CASE WHEN r.State='Pending' THEN 1 ELSE 0 END) AS PendingRows
                FROM lex.Imports b JOIN lex.ImportRows r ON r.Batch=b.Id
                GROUP BY b.Id,b.Collection ORDER BY b.Id DESC
                """
            )
            .ToListAsync(ct);

    public IReadOnlyList<ImportLine> Parse(Stream file)
    {
        try
        {
            using var archive = new ZipArchive(file, ZipArchiveMode.Read, true);
            if (
                archive.Entries.Count > 500
                || archive.Entries.Sum(x => x.Length) > 48000000
            )
                throw Invalid();
            XDocument Read(string path)
            {
                var entry = archive.GetEntry(path) ?? throw Invalid();
                using var stream = entry.Open();
                using var reader = XmlReader.Create(
                    stream,
                    new XmlReaderSettings
                    {
                        DtdProcessing = DtdProcessing.Prohibit,
                        XmlResolver = null,
                        MaxCharactersInDocument = 24000000,
                    }
                );
                return XDocument.Load(reader);
            }
            XNamespace ns =
                "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
            var shared =
                archive.GetEntry("xl/sharedStrings.xml") == null
                    ? []
                    : Read("xl/sharedStrings.xml")
                        .Descendants(ns + "si")
                        .Select(x => x.Value)
                        .ToArray();
            var lines = new List<ImportLine>();
            foreach (
                var row in Read("xl/worksheets/sheet1.xml")
                    .Descendants(ns + "row")
            )
            {
                string Value(char column)
                {
                    var cell = row.Elements(ns + "c")
                        .FirstOrDefault(c =>
                            (string?)c.Attribute("r") is { Length: > 1 } address
                            && address[0] == column
                            && char.IsAsciiDigit(address[1])
                        );
                    if (cell == null)
                        return "";
                    var raw = cell.Element(ns + "v")?.Value
                        ?? cell.Element(ns + "is")?.Value
                        ?? "";
                    return (
                        (string?)cell.Attribute("t") == "s"
                            ? shared[int.Parse(raw)]
                            : raw
                    ).Trim();
                }
                if (string.IsNullOrEmpty(Value('B')))
                    continue;
                if (
                    !int.TryParse(Value('A'), out _)
                    && lines.Count == 0
                    && ((string?)row.Attribute("r")) == "1"
                )
                    continue;
                lines.Add(
                    new(
                        Value('B'),
                        Value('D'),
                        Value('E').ToUpperInvariant(),
                        Value('A'),
                        Value('C'),
                        Value('F'),
                        Value('G'),
                        Value('H'),
                        Value('I'),
                        Value('D')
                    )
                );
            }
            return lines;
        }
        catch (Exception ex)
            when (ex
                    is InvalidDataException
                        or XmlException
                        or FormatException
                        or IndexOutOfRangeException
                        or OverflowException
            )
        {
            throw Invalid();
        }
    }

    private static UseCaseException Invalid() =>
        new(422, "validation.failed", "Invalid vocabulary spreadsheet.");

    public async Task<long> InsertAsync(
        string collection,
        IReadOnlyList<ImportLine> lines,
        CancellationToken ct
    )
    {
        var id = (
            await db
                .Database.SqlQuery<long>(
                    $"INSERT lex.Imports(Collection) OUTPUT inserted.Id AS [Value] VALUES({collection})"
                )
                .ToListAsync(ct)
        ).Single();
        var json = JsonSerializer.Serialize(lines);
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"""
INSERT lex.ImportRows(Batch,Label,Part,Level,WordId,Source)
SELECT {id},l.Label,l.Part,l.Level,w.Id,j.value FROM OPENJSON({json}) j
CROSS APPLY OPENJSON(j.value) WITH(Label nvarchar(300),Part nvarchar(80),Level varchar(2)) l
OUTER APPLY(SELECT TOP 1 Id FROM lex.Entries WHERE State='Live' AND Headword=l.Label AND PartOfSpeech=l.Part ORDER BY Id) w
ORDER BY CONVERT(int,j.[key])
""",
            ct
        );
        return id;
    }

    public Task<List<ImportedWord>> LoadAsync(
        long? batch,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<ImportedWord>(
                $"SELECT r.Batch,i.Collection,r.Id,r.Label,r.Part,r.Level,r.WordId,r.State,r.Topics,r.Source,r.Stamp FROM lex.ImportRows r JOIN lex.Imports i ON i.Id=r.Batch WHERE ({batch} IS NULL AND r.State='Approved') OR r.Batch={batch} ORDER BY r.Id"
            )
            .ToListAsync(ct);

    public Task<Dictionary<long, ImportMatch>> MatchesAsync(
        long batch,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<ImportMatch>(
                $"""
                SELECT r.Id,r.Copies,COUNT(e.Id) AS Matches,
                       MAX(CASE WHEN e.State='Live' THEN e.Id END) AS LiveId,
                       MAX(CONVERT(bigint,e.Stamp)) AS EntryStamp
                FROM (
                    SELECT Id,Label,Part,COUNT(*) OVER(PARTITION BY Label,Part) AS Copies
                    FROM lex.ImportRows WHERE Batch={batch}
                ) r
                LEFT JOIN lex.Entries e WITH(HOLDLOCK)
                    ON e.Headword=r.Label AND e.PartOfSpeech=r.Part
                GROUP BY r.Id,r.Copies
                """
            )
            .ToDictionaryAsync(x => x.Id, ct);

    public async Task InsertApprovedAsync(
        Guid actor,
        long batch,
        long topic,
        IReadOnlyList<ImportedWord> items,
        CancellationToken ct
    )
    {
        // The caller holds catalog:vocabulary through commit. Only server-selected
        // row identifiers cross this boundary, never content supplied by the browser.
        var ids = JsonSerializer.Serialize(items.Select(x => x.Id));
        var topics = JsonSerializer.Serialize(new[] { topic });
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                DECLARE @new TABLE(Headword nvarchar(140), Part varchar(24), Id bigint, PRIMARY KEY(Headword,Part));
                DECLARE @senses TABLE(EntryId bigint PRIMARY KEY, Id bigint);
                DECLARE @chosen TABLE(Id bigint PRIMARY KEY, Label nvarchar(140), Part varchar(24),
                    Source nvarchar(max), SourceNote nvarchar(400), Cefr tinyint, WordId bigint);
                INSERT @chosen
                SELECT r.Id,r.Label,LOWER(r.Part),r.Source,CONCAT(i.Collection,' #',r.Batch,'/',r.Id),
                       CASE r.Level WHEN 'A1' THEN 1 WHEN 'A2' THEN 2 WHEN 'B1' THEN 3
                           WHEN 'B2' THEN 4 WHEN 'C1' THEN 5 WHEN 'C2' THEN 6 END,r.WordId
                FROM OPENJSON({ids}) j JOIN lex.ImportRows r ON r.Id=CONVERT(bigint,j.value)
                JOIN lex.Imports i ON i.Id=r.Batch
                WHERE r.Batch={batch} AND r.State='Pending';

                INSERT lex.Entries(Headword,PartOfSpeech,EditedBy,IpaUs,SourceNote)
                OUTPUT inserted.Headword,inserted.PartOfSpeech,inserted.Id INTO @new
                SELECT Label,Part,{actor},JSON_VALUE(Source,'$.IpaUs'),SourceNote
                FROM @chosen WHERE WordId IS NULL;

                INSERT lex.Senses(EntryId,SenseNo,Cefr,MeaningVi)
                OUTPUT inserted.EntryId,inserted.Id INTO @senses
                SELECT n.Id,1,c.Cefr,JSON_VALUE(c.Source,'$.MeaningVi')
                FROM @chosen c JOIN @new n ON n.Headword=c.Label AND n.Part=c.Part;

                INSERT lex.Usages(SenseId,Kind,TextEn,TextVi,SortNo)
                SELECT s.Id,'Example',JSON_VALUE(c.Source,'$.ExampleEn'),JSON_VALUE(c.Source,'$.ExampleVi'),1
                FROM @chosen c JOIN @new n ON n.Headword=c.Label AND n.Part=c.Part
                JOIN @senses s ON s.EntryId=n.Id;

                UPDATE e SET State='Live' FROM lex.Entries e JOIN @senses s ON s.EntryId=e.Id;
                UPDATE r SET State='Approved', Topics={topics}, WordId=e.Id
                FROM lex.ImportRows r JOIN @chosen c ON c.Id=r.Id
                LEFT JOIN @new n ON n.Headword=c.Label AND n.Part=c.Part
                JOIN lex.Entries e ON e.Id=COALESCE(c.WordId,n.Id) AND e.State='Live'
                    AND e.Headword=c.Label AND e.PartOfSpeech=c.Part
                WHERE r.State='Pending';
                IF @@ROWCOUNT <> {items.Count} THROW 51103,'Stale vocabulary source.',1;
                """,
                ct
            );
        }
        catch (Microsoft.Data.SqlClient.SqlException ex)
            when (ex.Number is 51103 or 2601 or 2627)
        {
            throw new UseCaseException(
                409,
                "resource.changed",
                "Refresh import."
            );
        }
    }

    public Task<ImportedWord?> RowAsync(
        long batch,
        long row,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<ImportedWord>(
                $"SELECT r.Batch,i.Collection,r.Id,r.Label,r.Part,r.Level,r.WordId,r.State,r.Topics,r.Source,r.Stamp FROM lex.ImportRows r JOIN lex.Imports i ON i.Id=r.Batch WHERE r.Batch={batch} AND r.Id={row}"
            )
            .SingleOrDefaultAsync(ct);

    public async Task MatchAsync(
        long row,
        long word,
        byte[] stamp,
        CancellationToken ct
    )
    {
        if (
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE lex.ImportRows SET WordId={word} WHERE Id={row} AND Stamp={stamp} AND State='Pending' AND WordId IS NULL",
                ct
            ) != 1
        )
            throw new UseCaseException(
                409,
                "resource.changed",
                "Refresh import."
            );
    }

    public async Task DecideAsync(
        long row,
        long? word,
        string level,
        long[] topics,
        byte[] stamp,
        CancellationToken ct
    )
    {
        var state = word == null ? "Rejected" : "Approved";
        var json = JsonSerializer.Serialize(topics);
        if (
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE lex.ImportRows SET WordId={word},Level={level},Topics={json},State={state} WHERE Id={row} AND Stamp={stamp}",
                ct
            ) != 1
        )
            throw new UseCaseException(
                409,
                "resource.changed",
                "Refresh import."
            );
    }

    public Task SaveAsync(
        long id,
        VocabularyLink[] links,
        CancellationToken ct
    ) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"INSERT lex.Assignments(PathId,Links) VALUES({id},{JsonSerializer.Serialize(links)})",
            ct
        );

    public async Task<VocabularyLink[]> LinksAsync(
        long id,
        CancellationToken ct
    )
    {
        var json = await db
            .Database.SqlQuery<string>(
                $"SELECT Links AS [Value] FROM lex.Assignments WHERE PathId={id}"
            )
            .SingleOrDefaultAsync(ct);
        return json == null
            ? []
            : JsonSerializer.Deserialize<VocabularyLink[]>(json)!;
    }

    public Task<HashSet<long>> CompletedAsync(
        Guid actor,
        long id,
        CancellationToken ct
    ) =>
        db
            .Database.SqlQuery<long>(
                $"SELECT DISTINCT a.LessonId AS [Value] FROM study.vStudyCompletions a JOIN catalog.PathItems i ON i.LessonId=a.LessonId JOIN catalog.PathGroups g ON g.Id=i.GroupId WHERE g.PathId={id} AND a.LearnerId={actor}"
            )
            .ToHashSetAsync(ct);
}
