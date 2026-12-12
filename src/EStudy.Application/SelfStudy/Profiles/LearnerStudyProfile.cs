using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;

namespace EStudy.Application.SelfStudy.Profiles;

public sealed record LearnerStudyProfile(StudyPreferences Preferences)
{
    public Dictionary<string, SavedWordSchedule> Bank { get; set; } = [];
    public bool BankMigrated { get; set; }
    public SavedVocabularySet[] Sets { get; set; } = [];
    public string[] DictionaryHistory { get; set; } = [];
    public DateOnly[] CheckIns { get; set; } = [];
}
