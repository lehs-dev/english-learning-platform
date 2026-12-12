namespace EStudy.Application.Learning;

public sealed record VideoReadSnapshot(
    Guid CourseVersionId,
    Guid LessonId,
    Guid BlockId,
    VideoResource? Video,
    VideoResource? Captions,
    VideoResource? Transcript,
    string? TranscriptText,
    string Kind = "video",
    bool AllowMissingCompanions = false
);
