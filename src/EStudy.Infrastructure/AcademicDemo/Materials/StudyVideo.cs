namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record StudyVideo(
    string Key,
    string Title,
    string Path,
    int Duration,
    StudyVideoCue[] Cues
);
