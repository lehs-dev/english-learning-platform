using System.Text.RegularExpressions;
using EStudy.Application.Common;

namespace EStudy.Application.Identity.V2;

internal static partial class V2IdentityValidation
{
    internal static string Email(string? value)
    {
        var email = value?.Trim().ToLowerInvariant();
        if (
            email is null
            || email.Length is < 3 or > 256
            || email.Any(char.IsControl)
            || !System.Net.Mail.MailAddress.TryCreate(email, out var address)
            || !string.Equals(address.Address, email, StringComparison.Ordinal)
        )
            throw Invalid(
                "identity.invalid_email",
                "Provide a valid email address."
            );
        return email;
    }

    internal static string Password(string? value)
    {
        if (value is not { Length: >= 8 and <= 128 })
            throw Invalid(
                "identity.invalid_password",
                "Password does not meet the requirements."
            );
        return value;
    }

    internal static string DisplayName(string? value)
    {
        var name = value?.Trim();
        if (name is not { Length: >= 1 and <= 100 } || name.Any(char.IsControl))
            throw Invalid("validation.failed", "Display name is invalid.");
        return name;
    }

    internal static string Handle(string? value)
    {
        var handle = value?.Trim();
        if (
            handle is not { Length: >= 3 and <= 40 }
            || !HandlePattern().IsMatch(handle)
        )
            throw Invalid("validation.failed", "Handle is invalid.");
        return handle;
    }

    internal static UseCaseException Invalid(string code, string message) =>
        new(422, code, message);

    [GeneratedRegex("^[^@\\s]+$")]
    private static partial Regex HandlePattern();
}
