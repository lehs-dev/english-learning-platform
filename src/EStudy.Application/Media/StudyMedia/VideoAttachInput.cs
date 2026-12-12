namespace EStudy.Application.Media;

public sealed record VideoAttachInput(
    Guid ExpectedAccountId,
    Guid Revision,
    Guid VideoAssetId,
    Guid? CaptionsAssetId = null,
    Guid? TranscriptAssetId = null,
    string? Kind = null,
    bool Replace = false,
    string? Title = null
);
