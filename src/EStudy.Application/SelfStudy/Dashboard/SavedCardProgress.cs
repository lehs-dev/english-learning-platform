namespace EStudy.Application.SelfStudy;

public sealed record SavedCardProgress(
    int Stage,
    DateTimeOffset DueAt,
    string Due
);
