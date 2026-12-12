namespace EStudy.Application.Content;

public sealed record CourseDto(
    Guid Id,
    Guid CourseId,
    string Title,
    string Level,
    string Status,
    Guid Revision,
    string? ReviewNote,
    IReadOnlyList<LessonDto> Lessons,
    string? Summary = null,
    string? Objective = null,
    IReadOnlyList<TopicDto>? Topics = null,
    IReadOnlyList<SectionDto>? Sections = null,
    int VersionNumber = 1,
    Guid? BasedOnVersionId = null,
    decimal? PassThresholdOverride = null,
    int PriceVnd = 0,
    bool CanArchive = false
)
{
    public string? PublicationState { get; init; }
}
