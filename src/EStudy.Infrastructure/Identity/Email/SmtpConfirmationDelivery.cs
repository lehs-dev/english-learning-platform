using System.Net;
using System.Net.Mail;
using EStudy.Application.Identity;
using Microsoft.Extensions.Logging;

namespace EStudy.Infrastructure.Identity;

internal sealed class SmtpConfirmationDelivery(
    SmtpSettings settings,
    ILogger<SmtpConfirmationDelivery> logger
)
    : EStudy.Application.Identity.Profiles.IAdminDelivery,
        IConfirmationDelivery,
        IPasswordRecoveryDelivery,
        ITeacherRecoveryDelivery
{
    public Task SendInviteAsync(
        string email,
        string token,
        CancellationToken ct
    ) =>
        SendMailAsync(
            email,
            "EStudy – lời mời quản trị",
            "Đặt mật khẩu quản trị trong 30 phút tại liên kết sau.\n"
                + new Uri(
                    settings.Origin,
                    "/reset-password#token=" + Uri.EscapeDataString(token)
                ).AbsoluteUri,
            ct
        );

    public Task SendAsync(EmailConfirmation confirmation, CancellationToken ct)
    {
        var link = BuildLink(
            "/confirm-email",
            confirmation.UserId,
            confirmation.Token
        );
        return SendMailAsync(
            confirmation.Email,
            "EStudy – xác thực email",
            "Chỉ xác thực nếu chính bạn đã đăng ký EStudy. Mở liên kết trong 24 giờ:\n"
                + link
                + "\nNếu bạn không đăng ký, hãy bỏ qua email này.",
            ct
        );
    }

    public Task SendResetLinkAsync(
        PasswordResetLink reset,
        CancellationToken ct
    )
    {
        var link = BuildLink("/reset-password", reset.UserId, reset.Token);
        return SendMailAsync(
            reset.Email,
            "EStudy – đặt lại mật khẩu",
            "Mở liên kết trong 30 phút để đặt lại mật khẩu:\n"
                + link
                + "\nNếu bạn không yêu cầu, hãy bỏ qua email này.",
            ct
        );
    }

    public Task SendTeacherRecoveryAsync(
        TeacherRecoveryLink recovery,
        CancellationToken ct
    )
    {
        var link = new Uri(
            settings.Origin,
            "/teacher-recovery-email#userId="
                + recovery.UserId
                + "&email="
                + Uri.EscapeDataString(recovery.Email)
                + "&token="
                + Uri.EscapeDataString(recovery.Token)
        ).AbsoluteUri;
        return SendMailAsync(
            recovery.Email,
            "EStudy – xác thực email khôi phục Teacher",
            "Đăng nhập bằng tài khoản Teacher đã yêu cầu rồi mở liên kết trong 24 giờ:\n"
                + link
                + "\nNếu bạn không yêu cầu, hãy bỏ qua email này.",
            ct
        );
    }

    public Task SendChangedNoticeAsync(string email, CancellationToken ct) =>
        SendMailAsync(
            email,
            "EStudy – mật khẩu đã được thay đổi",
            "Mật khẩu tài khoản EStudy của bạn đã được thay đổi. Các phiên cũ đã bị thu hồi. "
                + "Nếu bạn không thực hiện, hãy yêu cầu đặt lại mật khẩu và liên hệ hỗ trợ.",
            ct
        );

    private string BuildLink(string path, Guid userId, string token) =>
        // Fragment avoids sending secrets in HTTP paths/proxy logs. Only configured trusted origin.
        new Uri(
            settings.Origin,
            path + "#userId=" + userId + "&token=" + Uri.EscapeDataString(token)
        ).AbsoluteUri;

    private async Task SendMailAsync(
        string email,
        string subject,
        string body,
        CancellationToken ct
    )
    {
        using var message = new MailMessage(
            settings.From,
            email,
            subject,
            body
        );
        using var smtp = new SmtpClient(settings.Host, settings.Port)
        {
            EnableSsl = settings.EnableSsl,
            UseDefaultCredentials = false,
        };
        if (settings.Username is { Length: > 0 } username)
            smtp.Credentials = new NetworkCredential(
                username,
                settings.Password
            );
        try
        {
            await smtp.SendMailAsync(message, ct);
        }
        catch (SmtpException)
        {
            // Database changes are already committed. Do not log exception text or message contents.
            logger.LogWarning("Identity email delivery failed.");
        }
    }
}
