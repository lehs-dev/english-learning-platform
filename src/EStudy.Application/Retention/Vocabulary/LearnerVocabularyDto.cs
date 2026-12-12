namespace EStudy.Application.Retention;

public sealed record LearnerVocabularyDto(
    Guid Id,
    Guid EntryId,
    int Stage,
    DateTimeOffset DueAt,
    DateTimeOffset AddedAt,
    string PolicyVersion,
    bool IsSuspended,
    Guid Revision
);
