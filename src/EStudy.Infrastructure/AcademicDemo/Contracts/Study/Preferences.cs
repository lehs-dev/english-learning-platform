namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record Preferences(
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
