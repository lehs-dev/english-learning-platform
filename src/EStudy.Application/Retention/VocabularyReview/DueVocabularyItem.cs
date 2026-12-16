namespace EStudy.Application.Retention;

public sealed record DueVocabularyItem(
    Guid Id,
    Guid EntryId,
    string DisplayTerm,
    string Meaning,
    string? Ipa,
    int Stage,
    DateTimeOffset DueAt,
    Guid Revision
);
