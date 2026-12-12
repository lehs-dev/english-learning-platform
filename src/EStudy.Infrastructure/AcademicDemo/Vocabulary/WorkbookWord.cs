using EStudy.Domain.Retention;

namespace EStudy.Infrastructure.AcademicDemo;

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
        AcademicBootstrap.Stable(
            $"vocab-workbook-v1:{VocabularyEntry.NormalizeTerm(Term)}|{Part}|{Level}|{Context}|{Meaning}"
        );
}
