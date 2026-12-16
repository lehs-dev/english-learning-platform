namespace EStudy.Infrastructure.Media;

internal sealed record BundledMediaFile(
    string File,
    string Mime,
    string Sha256
);
