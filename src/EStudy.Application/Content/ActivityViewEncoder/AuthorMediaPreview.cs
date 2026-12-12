namespace EStudy.Application.Content;

public sealed record AuthorMediaPreview(
    Guid VideoAssetId,
    Guid? CaptionsAssetId,
    string Kind = "video",
    Guid? TranscriptAssetId = null
);
