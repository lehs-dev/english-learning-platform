namespace EStudy.Infrastructure.Persistence.Platform;

// Use datetime2(3) precision for both in-memory decisions and subsequent reads.
internal sealed class PlatformClock : TimeProvider
{
    public override DateTimeOffset GetUtcNow() =>
        DateTimeOffset.FromUnixTimeMilliseconds(
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
        );
}
