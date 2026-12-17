namespace EStudy.Domain.Learning.Attempts;

public sealed record AttemptOption(
    short ChoiceNo,
    string Label,
    bool IsCorrect
);
