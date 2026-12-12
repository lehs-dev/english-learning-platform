namespace EStudy.Application.Content;

public sealed record LessonDto(
    Guid Id,
    Guid SectionId,
    string Title,
    int Position,
    IReadOnlyList<ContentBlockDto> Blocks,
    decimal? PassThresholdOverride = null
);
