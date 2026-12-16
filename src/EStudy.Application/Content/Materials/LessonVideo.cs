namespace EStudy.Application.Content.Materials;

public sealed record LessonVideo(
    string Media,
    int Duration,
    bool CustomCaptions,
    LessonCaption[] Cues
);
