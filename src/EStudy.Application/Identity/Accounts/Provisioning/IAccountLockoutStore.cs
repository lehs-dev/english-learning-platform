namespace EStudy.Application.Identity.Accounts.Provisioning;

public interface IAccountLockoutStore
{
    Task<AccountAccessSnapshot?> FindStateAsync(
        Guid accountId,
        CancellationToken ct
    );
    Task<AccountLockoutSnapshot?> FindLockoutAsync(
        Guid accountId,
        CancellationToken ct
    );
    Task<bool> ResetFailedAttemptsAsync(Guid accountId, CancellationToken ct);
    Task<bool> ClearLockoutAsync(Guid accountId, CancellationToken ct);
    Task<Guid> RecordChangeAsync(
        Guid accountId,
        DateTimeOffset now,
        CancellationToken ct
    );
}
