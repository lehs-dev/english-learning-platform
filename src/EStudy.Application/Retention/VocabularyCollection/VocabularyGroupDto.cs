namespace EStudy.Application.Retention;

public sealed record VocabularyGroupDto(
    Guid Id,
    string Title,
    string Level,
    string TopicSlug,
    int Position
);
