namespace EStudy.Application.Learning;

public sealed record CompletionSectionTarget(
    Guid CourseId,
    Guid? LogicalSectionId
);
