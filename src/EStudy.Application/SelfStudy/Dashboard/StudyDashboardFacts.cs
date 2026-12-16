using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.Learning;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy;

public sealed record StudyDashboardFacts(
    VocabularyWord[] Words,
    (VocabularyWord Word, LearnerVocabulary Card)[] Saved,
    LearningProfile? Learning,
    Guid? AvatarRevision,
    SelfStudySession[] Sessions,
    IReadOnlyList<StudyCompletionFact> Completed,
    IReadOnlyList<CourseCompletionFact> CourseCompletions,
    StudyHistoryItem[] History,
    Dictionary<string, StudyModuleStatistics> ModuleStatistics
);
