namespace EStudy.Application.Identity.Profiles;

public sealed record LearningTotals(
    int ActiveLearners,
    int CompletedSelfStudyLessons,
    int CompletedClassLessons,
    int CheckIns
);
