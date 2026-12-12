using EStudy.Infrastructure.AcademicDemo.Contracts;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record StudyProfile(Preferences Preferences)
{
    public Dictionary<string, CardSchedule> Bank { get; set; } = [];
    public bool BankMigrated { get; set; }
    public WordSet[] Sets { get; set; } = [];
    public string[] DictionaryHistory { get; set; } = [];
    public DateOnly[] CheckIns { get; set; } = [];
}
