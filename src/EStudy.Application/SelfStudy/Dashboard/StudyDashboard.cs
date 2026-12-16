using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;

namespace EStudy.Application.SelfStudy;

public sealed record StudyDashboard(
    StudyPreferences Preferences,
    Guid? AvatarRevision,
    string TimeZoneId,
    long Xp,
    int Streak,
    string Day,
    HashSet<string> Done,
    IEnumerable<string> Saved,
    IEnumerable<VocabularyWord> SavedWords,
    Dictionary<string, SavedCardProgress> Srs,
    SavedVocabularySet[] CustomSets,
    string[] DictionaryHistory,
    IReadOnlyList<StudyPlanItem> DailyPlan,
    HashSet<string> TodayDone,
    StudyHistoryItem[] History,
    Dictionary<string, StudyModuleStatistics> ModuleStatistics,
    DateTimeOffset CalculatedAt,
    long DurationSeconds,
    IEnumerable<WeeklyStudyActivity> WeeklyActivity,
    StudyModuleProgress[] ModuleProgress,
    int DueWords,
    StudyCurriculumProgress? Curriculum,
    IEnumerable<StudySessionResponse> Sessions
);
