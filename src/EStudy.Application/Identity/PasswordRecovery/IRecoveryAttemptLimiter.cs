namespace EStudy.Application.Identity;

public interface IRecoveryAttemptLimiter
{
    bool TryAcquire(Guid userId);
}
