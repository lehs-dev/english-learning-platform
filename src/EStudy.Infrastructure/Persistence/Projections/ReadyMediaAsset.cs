using EStudy.Domain.Media;

namespace EStudy.Infrastructure.Persistence;

internal sealed record ReadyMediaAsset(MediaAsset Asset, byte[] Bytes);
