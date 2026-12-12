namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record LessonMedia(
    string Title,
    LessonFile Primary,
    LessonFile Transcript
);
