namespace EStudy.Application.Identity;

public interface IPasswordRecoveryDelivery
{
    Task SendResetLinkAsync(PasswordResetLink reset, CancellationToken ct);
    Task SendChangedNoticeAsync(string email, CancellationToken ct);
}
