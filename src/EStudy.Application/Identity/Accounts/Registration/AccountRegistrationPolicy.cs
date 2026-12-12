using System.Net.Mail;
using EStudy.Application.Common;
using EStudy.Application.Identity.Accounts.Provisioning;

namespace EStudy.Application.Identity.Accounts.Registration;

public static class AccountRegistrationPolicy
{
    public static AccountRegistrationDetails Validate(
        RegisterAccountRequest input
    )
    {
        var name = input.Name?.Trim();
        var email = input.Email?.Trim().ToLowerInvariant();
        if (name is not { Length: >= 2 and <= 40 } || name.Any(char.IsControl))
            throw new UseCaseException(
                400,
                "academic.invalid_display_name",
                "Tên hiển thị phải có từ 2 đến 40 ký tự và không chứa ký tự điều khiển."
            );
        if (
            email is not { Length: > 0 and <= 254 }
            || email.Any(char.IsControl)
            || !MailAddress.TryCreate(email, out var address)
            || address.Address != email
            || address.User.Length > 64
            || !address.Host.Contains('.')
            || Uri.CheckHostName(address.Host) != UriHostNameType.Dns
        )
            throw AccountErrors.InvalidEmail();
        if (input.Password is not { Length: >= 8 and <= 128 } password)
            throw AccountErrors.InvalidPassword();
        if (
            !string.Equals(
                input.ConfirmPassword,
                password,
                StringComparison.Ordinal
            )
        )
            throw new UseCaseException(
                400,
                "academic.password_mismatch",
                "Mật khẩu xác nhận chưa khớp."
            );
        return new(name, email, password);
    }

    public static void RequireLearnerRole(AccountRoleSnapshot? role)
    {
        if (
            role is null
            || role.ClaimCount != 0
            || role.IsArchived
            || role.HasGovernedGrants
        )
            throw new InvalidOperationException(
                "Learner role is not safely initialized."
            );
    }
}
