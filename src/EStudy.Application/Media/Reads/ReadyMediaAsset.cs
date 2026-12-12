using EStudy.Domain.Media;

namespace EStudy.Application.Media;

internal sealed record ReadyMediaAsset(MediaAsset Asset, byte[] Bytes);
