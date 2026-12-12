using EStudy.Application.Engagement;

namespace EStudy.Application.Learning;

public sealed record LearnerHomeDto(
    Guid AccountId,
    OpenLearningSessionDto? OpenSession,
    int DueVocabularyCount,
    LearningPathSelectionResponse? PathSelection,
    IReadOnlyList<ProgressEnrollmentDto> RecentEnrollments,
    long TotalXp,
    StudyDaySummary StudyDay
);
