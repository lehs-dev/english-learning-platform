namespace EStudy.Domain.Catalog;

public sealed record LessonPart(
    LessonBlock Block,
    IReadOnlyList<Choice> Choices
);
