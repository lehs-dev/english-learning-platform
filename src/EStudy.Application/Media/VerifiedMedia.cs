namespace EStudy.Application.Media;

public sealed record VerifiedMedia(
    string MimeType,
    long ByteLength,
    string ContentHash
);
