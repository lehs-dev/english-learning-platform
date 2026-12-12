namespace EStudy.Application.Identity;

public static class RecoveryAttemptPolicy
{
    public const int PermitLimit = 3;
    public static TimeSpan Window => TimeSpan.FromMinutes(15);
}
