namespace EStudy.Application.Common;

public static class PlatformConcurrency
{
    public static void Check(byte[]? current, byte[]? expected)
    {
        if (
            current is null
                ? expected is not null
                : expected is null || !current.AsSpan().SequenceEqual(expected)
        )
            throw new UseCaseException(
                409,
                "platform.stale",
                "Refresh this record before making changes."
            );
    }
}
