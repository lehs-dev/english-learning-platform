using System.Threading.RateLimiting;
using EStudy.Application.Identity;

namespace EStudy.Infrastructure.Identity;

// Only existing eligible user IDs are partition keys. This is a single-process throttle;
// multi-instance/distributed limiting is a public-release gate, not a security token store.
internal sealed class PasswordRecoveryThrottle
    : IRecoveryAttemptLimiter,
        IDisposable
{
    private readonly PartitionedRateLimiter<Guid> limiter =
        PartitionedRateLimiter.Create<Guid, Guid>(id =>
            RateLimitPartition.GetFixedWindowLimiter(
                id,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = RecoveryAttemptPolicy.PermitLimit,
                    Window = RecoveryAttemptPolicy.Window,
                    QueueLimit = 0,
                }
            )
        );

    public bool TryAcquire(Guid userId)
    {
        using var lease = limiter.AttemptAcquire(userId);
        return lease.IsAcquired;
    }

    public void Dispose() => limiter.Dispose();
}
