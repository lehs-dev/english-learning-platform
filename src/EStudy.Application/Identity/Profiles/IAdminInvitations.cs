namespace EStudy.Application.Identity.Profiles;

public interface IAdminInvitations
{
    Task<List<AdminInvitation>> PendingAsync(CancellationToken ct);
    Task SaveAsync(AdminInvitation item, CancellationToken ct);
    Task RemoveAsync(long id, CancellationToken ct);
    Task<bool> HasManagerAsync(CancellationToken ct);
}
