namespace EStudy.Infrastructure.Persistence;

internal sealed record ReadyMediaSet(
    ReadyMediaAsset Video,
    ReadyMediaAsset? Captions,
    ReadyMediaAsset? Transcript
);
