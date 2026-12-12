namespace EStudy.Application.Identity;

public interface IConfirmationDelivery
{
    Task SendAsync(EmailConfirmation confirmation, CancellationToken ct);
}
