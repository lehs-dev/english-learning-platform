namespace EStudy.Infrastructure.Retention;

internal sealed record VocabularyGroupEntryRow(
    Guid GroupId,
    Guid EntryId,
    int Position
);
