namespace EStudy.Application.Learning.Knowledge;

public sealed record ResultEntry(
    DateOnly StudyDate,
    string Skill,
    string Outcome,
    string Title,
    string Mode
);
