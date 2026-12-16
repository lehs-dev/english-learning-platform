namespace EStudy.Application.Identity.Accounts;

public interface IAccountAuthentication
{
    Task RegisterAsync(RegisterAccountRequest input, CancellationToken ct);
    Task LoginAsync(AccountCredentialsRequest input, CancellationToken ct);
    Task LoginTrialAsync(CancellationToken ct);
}
