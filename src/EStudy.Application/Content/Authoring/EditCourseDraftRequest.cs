namespace EStudy.Application.Content.Authoring;

public sealed record EditCourseDraftRequest(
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
