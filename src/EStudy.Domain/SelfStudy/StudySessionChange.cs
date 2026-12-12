namespace EStudy.Domain.SelfStudy;

public readonly record struct StudySessionChange(
    bool Changed,
    VocabularyReviewRequest? Review = null
);
