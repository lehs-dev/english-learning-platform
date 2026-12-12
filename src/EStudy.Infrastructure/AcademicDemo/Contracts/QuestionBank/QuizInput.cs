namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record QuizInput(
    Guid Revision,
    string? Title,
    Guid[]? QuestionIds,
    Guid[]? RefreshQuestionIds = null
);
