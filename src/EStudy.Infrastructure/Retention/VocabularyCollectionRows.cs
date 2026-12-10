using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Retention;

internal sealed record VocabularyCollectionRow(Guid Id, string Slug, string Title, bool IsPublished);

internal sealed record VocabularyGroupRow(Guid Id, Guid CollectionId, string Title, ProficiencyLevel Level, Guid TopicId, int Position);

internal sealed record VocabularyGroupEntryRow(Guid GroupId, Guid EntryId, int Position);
