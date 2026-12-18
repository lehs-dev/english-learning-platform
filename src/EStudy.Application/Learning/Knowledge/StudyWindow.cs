namespace EStudy.Application.Learning.Knowledge;

public sealed record StudyWindow(
    DateOnly Date,
    int Available,
    List<StudySuggestion> Suggestions
);
