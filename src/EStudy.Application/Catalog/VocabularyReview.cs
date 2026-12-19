using System.Security.Cryptography;
using System.Text.Json;

namespace EStudy.Application.Catalog;

public sealed class VocabularyReview
{
    public List<ImportedWord> Rows { get; }
    public ImportedWord[] Filtered { get; }
    public Dictionary<long, string[]> Issues { get; } = [];
    public ImportedWord[] Ready { get; }
    public byte[] Stamp { get; }

    public VocabularyReview(
        List<ImportedWord> rows,
        IReadOnlyDictionary<long, ImportMatch> matches,
        string term,
        string level
    )
    {
        Rows = rows;
        Filtered = rows.Where(r =>
                (level.Length == 0 || r.Level == level)
                && r.Label.Contains(term, StringComparison.OrdinalIgnoreCase)
            )
            .ToArray();
        foreach (var row in Filtered.Where(r => r.State == "Pending"))
        {
            var reasons = Check(row, matches[row.Id]).ToArray();
            if (reasons.Length != 0)
                Issues.Add(row.Id, reasons);
        }
        Ready = Filtered
            .Where(r => r.State == "Pending" && !Issues.ContainsKey(r.Id))
            .ToArray();
        Stamp = SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(
                new
                {
                    term,
                    level,
                    eligible = Ready.Select(r => new
                    {
                        r.Id,
                        r.Stamp,
                        matches[r.Id].EntryStamp,
                    }),
                }
            )
        );
    }

    private static IEnumerable<string> Check(
        ImportedWord row,
        ImportMatch match
    )
    {
        if (row.Source == null)
        {
            yield return "Thiếu dữ liệu nguồn";
            yield break;
        }
        var s = JsonSerializer.Deserialize<ImportLine>(row.Source)!;
        if (string.IsNullOrWhiteSpace(s.IpaUs))
            yield return "Thiếu IPA Mỹ";
        if (string.IsNullOrWhiteSpace(s.MeaningVi))
            yield return "Thiếu nghĩa tiếng Việt";
        if (string.IsNullOrWhiteSpace(s.ExampleEn))
            yield return "Thiếu ví dụ tiếng Anh";
        if (string.IsNullOrWhiteSpace(s.ExampleVi))
            yield return "Thiếu bản dịch ví dụ";
        if (!string.IsNullOrWhiteSpace(s.Note))
            yield return "Có ghi chú biên tập";
        if (
            row.Label.Length > 140
            || row.Part.Length > 24
            || s.IpaUs.Length > 180
            || s.MeaningVi.Length > 350
            || s.ExampleEn.Length > 900
            || s.ExampleVi.Length > 900
        )
            yield return "Vượt giới hạn độ dài của từ điển";
        if (!row.Part.All(c => char.IsAsciiLetter(c) || c is ' ' or '-' or '.'))
            yield return "Kiểm tra từ loại";
        if (match.Copies > 1)
            yield return "Trùng từ và từ loại trong tệp";
        if (
            row.WordId == null
                ? match.Matches != 0
                : match.Matches != 1 || match.LiveId != row.WordId
        )
            yield return "Cần đối chiếu mục từ trong từ điển";
    }
}
