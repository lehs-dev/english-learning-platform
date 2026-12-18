namespace EStudy.Application.Identity.Profiles;

public interface IPlatformCredentials
{
    Task CreateAsync(
        Guid id,
        string email,
        string password,
        CancellationToken ct,
        bool bootstrapAdmin = false
    );
    Task<PlatformTicket?> AuthenticateAsync(
        string email,
        string password,
        CancellationToken ct
    );
    Task<bool> IsCurrentAsync(PlatformTicket ticket, CancellationToken ct);
}
