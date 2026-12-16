namespace EStudy.Application.Identity;

public interface ISessionIdentity
{
    SessionIdentity? ReadCurrent();
    Task<string?> ReadSecurityStampAsync(Guid userId, CancellationToken ct);
}
