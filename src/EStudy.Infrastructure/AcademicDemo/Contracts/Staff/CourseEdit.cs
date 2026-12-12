namespace EStudy.Infrastructure.AcademicDemo.Contracts;

public sealed record CourseEdit(
    Guid Revision,
    string Action,
    string? Title,
    string? Summary,
    string? Objective,
    Guid? LessonId,
    Guid? BlockId,
    string? Prompt,
    string? Answer,
    string? Level,
    IReadOnlyList<string>? Topics,
    bool RequiresAcknowledgment = false,
    Guid? SectionId = null
);
