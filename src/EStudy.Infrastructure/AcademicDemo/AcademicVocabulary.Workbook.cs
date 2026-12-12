using System.Text.Json;
using EStudy.Domain.Retention;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicVocabulary
{
    internal const string WorkbookSource = "Oxford 5000 A1–C1 · Excel DRAFT do chủ dự án cung cấp";
    internal const string WorkbookLicense = "OwnerProvided-LocalAcademicDemo";
    private const string WorkbookAttribution = "Oxford 5000 (danh sách từ); nghĩa tiếng Việt và IPA theo tệp Excel đã cung cấp";
    private const string WorkbookEvidence =
        "Oxford-5000-A1-C1.DRAFT.xlsx, sheet Oxford 5000, SHA-256 94413b8b67649e7633cb8ce45f8408fe3d1de9b162b8d42ccba462547f63162e. Local academic demo input.";
    private static readonly Lazy<IReadOnlyDictionary<Guid, WorkbookWord>> Workbook = new(() =>
    {
        using var stream = typeof(AcademicVocabulary).Assembly
            .GetManifestResourceStream("EStudy.Infrastructure.AcademicDemo.oxford-vocabulary.json")
            ?? throw new InvalidOperationException("Missing bundled Excel vocabulary.");
        var rows = JsonSerializer.Deserialize<WorkbookWord[]>(stream, AcademicCatalog.Json)
            ?? throw new InvalidOperationException("Invalid bundled Excel vocabulary.");
        return rows.ToDictionary(row => row.EntryId);
    });

    private sealed record WorkbookWord(string Term, string Part, string Level, string Meaning, string? IpaUS, string? Context)
    {
        public Guid EntryId => AcademicBootstrap.Stable(
            $"vocab-workbook-v1:{VocabularyEntry.NormalizeTerm(Term)}|{Part}|{Level}|{Context}|{Meaning}");
    }

    private void StageWorkbook(HashSet<Guid> existingIds)
    {
        foreach (var (id, word) in Workbook.Value)
        {
            if (!existingIds.Add(id))
                continue;
            db.Add(VocabularyEntry.Create(id, "en", $"workbook-{id:N}", word.Term, word.Meaning,
                WorkbookSource, WorkbookLicense, WorkbookAttribution, WorkbookEvidence,
                Guid.NewGuid(), word.IpaUS, word.Part));
        }
    }
}
