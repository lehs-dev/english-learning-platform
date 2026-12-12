using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Identity;

// Immutable startup configuration; never include credentials in exception messages.
internal sealed record SmtpSettings(
    Uri Origin,
    string Host,
    int Port,
    bool EnableSsl,
    string From,
    string? Username,
    string? Password
)
{
    internal static SmtpSettings Read(
        IConfiguration config,
        IHostEnvironment environment
    )
    {
        if (
            !Uri.TryCreate(
                config["Email:PublicOrigin"],
                UriKind.Absolute,
                out var origin
            )
            || (
                origin.Scheme != "https"
                && !(
                    environment.IsDevelopment()
                    && origin.Scheme == "http"
                    && origin.IsLoopback
                )
            )
            || origin.AbsolutePath != "/"
            || origin.Query.Length != 0
            || origin.Fragment.Length != 0
            || origin.UserInfo.Length != 0
        )
            throw new InvalidOperationException(
                "Email:PublicOrigin must be a trusted HTTPS origin (loopback HTTP in Development)."
            );
        var host = config["Email:Host"]?.Trim();
        if (
            string.IsNullOrWhiteSpace(host)
            || Uri.CheckHostName(host) == UriHostNameType.Unknown
        )
            throw new InvalidOperationException(
                "Email:Host must be a valid SMTP host."
            );
        if (
            !int.TryParse(config["Email:Port"] ?? "587", out var port)
            || port is < 1 or > 65535
        )
            throw new InvalidOperationException(
                "Email:Port must be between 1 and 65535."
            );
        if (!bool.TryParse(config["Email:EnableSsl"] ?? "true", out var secure))
            throw new InvalidOperationException(
                "Email:EnableSsl must be a boolean."
            );
        if (
            !secure
            && (
                !environment.IsDevelopment()
                || host is not ("localhost" or "127.0.0.1" or "::1")
            )
        )
            throw new InvalidOperationException(
                "Email:EnableSsl may be false only for loopback Development."
            );
        var from = config["Email:From"];
        if (
            !MailAddress.TryCreate(from, out var address)
            || !string.Equals(address.Address, from, StringComparison.Ordinal)
        )
            throw new InvalidOperationException(
                "Email:From must be a valid mailbox."
            );
        var username = config["Email:Username"];
        var password = config["Email:Password"];
        if (
            string.IsNullOrWhiteSpace(username)
            != string.IsNullOrEmpty(password)
        )
            throw new InvalidOperationException(
                "Email:Username and Email:Password must be configured together."
            );
        return new(origin, host, port, secure, from!, username, password);
    }
}
