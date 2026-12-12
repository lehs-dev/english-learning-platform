namespace EStudy.Application.Retention;

public sealed record ReviewResult(
    Guid Id,
    Guid LearnerVocabularyId,
    string Rating,
    bool WasDue,
    string PolicyVersion,
    int PreviousStage,
    DateTimeOffset PreviousDueAt,
    int NextStage,
    DateTimeOffset NextDueAt,
    DateTimeOffset ReviewedAt,
    bool DueXpEligible,
    Guid Revision
);
