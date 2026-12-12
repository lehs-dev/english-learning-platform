using System.Threading.RateLimiting;

namespace EStudy.Infrastructure.Identity;

// Only existing eligible user IDs are partition keys. This is a single-process throttle;
// multi-instance/distributed limiting is a public-release gate, not a security token store.
internal sealed class PasswordRecoveryThrottle : IDisposable
{
    private readonly PartitionedRateLimiter<Guid> limiter =
        PartitionedRateLimiter.Create<Guid, Guid>(id =>
            RateLimitPartition.GetFixedWindowLimiter(
                id,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 3,
                    Window = TimeSpan.FromMinutes(15),
                    QueueLimit = 0,
                }
            )
        );

    internal bool TryAcquire(Guid userId)
    {
        using var lease = limiter.AttemptAcquire(userId);
        return lease.IsAcquired;
    }

    public void Dispose() => limiter.Dispose();
}
