namespace EStudy.Application.Identity.Profiles;

public interface IAdminDelivery
{
    Task SendInviteAsync(string email, string token, CancellationToken ct);
}
