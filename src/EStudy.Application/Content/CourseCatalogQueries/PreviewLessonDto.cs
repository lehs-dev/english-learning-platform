namespace EStudy.Application.Content;

public sealed record PreviewLessonDto(
    Guid Id,
    string Title,
    int Position,
    int QuizCount = 0,
    int VideoCount = 0,
    int AudioCount = 0
);
