using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using EStudy.Application.Common;

namespace EStudy.Application.Identity;

internal static class IdentityInput
{
    internal static string ValidatePassword(
        string? password,
        string? confirmation
    )
    {
        // Match the Identity password policy: ASCII classes, non-alphanumeric required.
        if (
            password is null
            || password.Length is < 8 or > 128
            || !password.Any(c => c is >= 'A' and <= 'Z')
            || !password.Any(c => c is >= 'a' and <= 'z')
            || !password.Any(c => c is >= '0' and <= '9')
            || !password.Any(c =>
                !(
                    c
                    is >= 'A'
                        and <= 'Z'
                        or >= 'a'
                        and <= 'z'
                        or >= '0'
                        and <= '9'
                )
            )
        )
            throw new UseCaseException(
                400,
                "identity.invalid_password",
                "Use 8–128 characters, uppercase, lowercase, digit and special character."
            );
        if (!string.Equals(password, confirmation, StringComparison.Ordinal))
            throw new UseCaseException(
                400,
                "identity.password_mismatch",
                "Passwords do not match."
            );
        return password;
    }

    internal static string ValidateEmail(string? value)
    {
        var email = value?.Trim();
        if (
            email is null
            || email.Length is < 1 or > 254
            || email.Any(char.IsControl)
            || !new EmailAddressAttribute().IsValid(email)
            || !MailAddress.TryCreate(email, out var address)
            || !string.Equals(address.Address, email, StringComparison.Ordinal)
        )
            throw new UseCaseException(
                400,
                "identity.invalid_email",
                "Provide a valid email address."
            );
        return email;
    }
}
