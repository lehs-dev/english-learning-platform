namespace EStudy.Application.Media;

internal sealed record ReadyMediaSet(
    ReadyMediaAsset Video,
    ReadyMediaAsset? Captions,
    ReadyMediaAsset? Transcript
);
