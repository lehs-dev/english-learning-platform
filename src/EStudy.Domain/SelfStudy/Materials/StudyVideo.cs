namespace EStudy.Domain.SelfStudy.Materials;

public sealed record StudyVideo(
    string Key,
    string Title,
    string Path,
    int Duration,
    StudyVideoCue[] Cues
);
