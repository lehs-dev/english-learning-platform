namespace EStudy.Application.Content;

public sealed record CoursePreview(
    Guid Id,
    Guid CourseId,
    string Title,
    string Level,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<PreviewLessonDto> Lessons,
    int PriceVnd = 0,
    string? Summary = null,
    string? Objective = null,
    Guid? TeacherId = null,
    string? TeacherName = null,
    IReadOnlyList<TopicDto>? Topics = null
)
{
    public const int DefaultLessonMinutes = 5;
    public int LessonCount => Lessons.Count;
    public int QuizCount => Lessons.Sum(lesson => lesson.QuizCount);
    public int VideoCount => Lessons.Sum(lesson => lesson.VideoCount);
    public int AudioCount => Lessons.Sum(lesson => lesson.AudioCount);
    public int EstimatedMinutes => LessonCount * DefaultLessonMinutes;
}
