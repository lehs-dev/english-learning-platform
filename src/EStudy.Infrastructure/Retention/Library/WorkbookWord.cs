using EStudy.Domain.Common;
using EStudy.Domain.Retention;

namespace EStudy.Infrastructure.Retention.Library;

internal sealed record WorkbookWord(
    string Term,
    string Part,
    string Level,
    string Meaning,
    string? IpaUS,
    string? Context
)
{
    public Guid EntryId =>
        StableIdentifier.Create(
            $"vocab-workbook-v1:{VocabularyEntry.NormalizeTerm(Term)}|{Part}|{Level}|{Context}|{Meaning}"
        );
}
