using EStudy.Domain.Content;

namespace EStudy.Infrastructure.Retention;

internal sealed record VocabularyGroupRow(
    Guid Id,
    Guid CollectionId,
    string Title,
    ProficiencyLevel Level,
    Guid TopicId,
    int Position
);
