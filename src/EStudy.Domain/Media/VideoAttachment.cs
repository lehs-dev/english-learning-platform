using EStudy.Domain.Common;

namespace EStudy.Domain.Media;

// Exact physical block owns this immutable binding. Clone makes a new
// binding for the new physical block; byte/rights identities do not change.
public sealed class VideoAttachment
{
    private VideoAttachment() { }

    public Guid BlockId { get; private set; }
    public Guid VideoAssetId { get; private set; }
    public Guid? CaptionsAssetId { get; private set; }
    public Guid? TranscriptAssetId { get; private set; }

    public static VideoAttachment Create(
        Guid block,
        Guid video,
        Guid? captions,
        Guid? transcript
    )
    {
        if (
            block == Guid.Empty
            || video == Guid.Empty
            || captions == Guid.Empty
            || transcript == Guid.Empty
            || video == captions
            || video == transcript
            || captions.HasValue && captions == transcript
        )
            throw new DomainException(
                "media.invalid_attachment",
                "Media and any companion files must be distinct."
            );
        return new VideoAttachment
        {
            BlockId = block,
            VideoAssetId = video,
            CaptionsAssetId = captions,
            TranscriptAssetId = transcript,
        };
    }

    public VideoAttachment CopyForBlock(Guid block) =>
        Create(block, VideoAssetId, CaptionsAssetId, TranscriptAssetId);

    internal void ReplaceWith(VideoAttachment next)
    {
        if (next.BlockId != BlockId)
            throw new DomainException(
                "media.invalid_attachment",
                "Attachment belongs to another block."
            );
        VideoAssetId = next.VideoAssetId;
        CaptionsAssetId = next.CaptionsAssetId;
        TranscriptAssetId = next.TranscriptAssetId;
    }
}
