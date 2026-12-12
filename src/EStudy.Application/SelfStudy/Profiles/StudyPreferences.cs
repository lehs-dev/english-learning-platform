namespace EStudy.Application.SelfStudy.Profiles;

public sealed record StudyPreferences(
    string? Name,
    string Level,
    string TargetLevel,
    string Goal,
    string Certificate,
    string Accent,
    int Minutes,
    bool Privacy,
    bool Onboarded,
    Guid? Revision = null
);
