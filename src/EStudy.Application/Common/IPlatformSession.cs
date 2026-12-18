namespace EStudy.Application.Common;

public interface IPlatformSession
{
    Task<IApplicationTransaction> BeginAsync(CancellationToken ct);
    bool IsDeadlock(Exception error);
    Task LockAsync(string resource, CancellationToken ct);
    Task RequireAsync(Guid actorId, string permission, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    void Audit(
        Guid actorId,
        string action,
        string target,
        string key,
        string? reason,
        DateTime utc
    );
}
