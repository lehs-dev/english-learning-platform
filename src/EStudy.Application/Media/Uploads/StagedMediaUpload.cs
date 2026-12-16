namespace EStudy.Application.Media;

public sealed class StagedMediaUpload(Stream bytes, VerifiedMedia verified)
    : IDisposable
{
    public Stream Bytes { get; } = bytes;
    public VerifiedMedia Verified { get; } = verified;

    public void Dispose() => Bytes.Dispose();
}
