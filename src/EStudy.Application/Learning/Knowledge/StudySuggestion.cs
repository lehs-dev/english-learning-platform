namespace EStudy.Application.Learning.Knowledge;

public sealed record StudySuggestion(
    KnowledgeSummary Target,
    PracticeOption Lesson,
    string Reason
);
