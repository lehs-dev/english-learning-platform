using System.Text.Json;
using EStudy.Infrastructure.SelfStudy.Catalog;

namespace EStudy.Infrastructure.Retention.Library;

internal static class EmbeddedVocabularyWorkbook
{
    internal static IReadOnlyDictionary<Guid, WorkbookWord> Entries =>
        Content.Value;

    private static readonly Lazy<
        IReadOnlyDictionary<Guid, WorkbookWord>
    > Content = new(() =>
    {
        using var stream =
            typeof(EmbeddedVocabularyWorkbook).Assembly.GetManifestResourceStream(
                "EStudy.Infrastructure.Retention.Library.Data.oxford-vocabulary.json"
            )
            ?? throw new InvalidOperationException(
                "Missing bundled Excel vocabulary."
            );
        var rows = JsonSerializer.Deserialize<WorkbookWord[]>(
            stream,
            EmbeddedStudyCatalog.Json
        )
            ?? throw new InvalidOperationException(
                "Invalid bundled Excel vocabulary."
            );
        return rows.ToDictionary(row => row.EntryId);
    });
}
