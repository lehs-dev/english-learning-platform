namespace EStudy.Infrastructure.Media;

internal sealed record BundledLessonMedia(
    string Title,
    BundledMediaFile Primary,
    BundledMediaFile Transcript
);
