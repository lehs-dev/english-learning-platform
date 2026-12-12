namespace EStudy.Application.Media;

public sealed record MediaAssetView(
    Guid Id,
    string MimeType,
    long ByteLength,
    string Status,
    Guid Revision,
    string Attribution
);
