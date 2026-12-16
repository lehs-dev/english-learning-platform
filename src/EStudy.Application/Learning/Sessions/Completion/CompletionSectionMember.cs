namespace EStudy.Application.Learning;

public sealed record CompletionSectionMember(
    Guid SectionId,
    Guid? LogicalLessonId
);
