namespace EStudy.Application.Identity.Accounts.Authentication;

public static class AccountSignInPolicy
{
    public static string Identifier(AccountCredentialsRequest input)
    {
        if (
            input.Email is not { Length: > 0 and <= 254 }
            || input.Password is not { Length: > 0 and <= 128 }
        )
            throw AccountErrors.InvalidLogin();
        return input.Email.Trim();
    }

    public static bool IsTeacherUsername(string identifier, string? portal) =>
        portal != "admin"
        && identifier.Length == 34
        && identifier.StartsWith("t_", StringComparison.Ordinal)
        && !identifier.Contains('@');

    public static void RequireAccess(
        AccountAccessSnapshot? state,
        bool administrator,
        bool trial,
        bool teacherOnly
    )
    {
        if (
            state is null
            || state.IsSuspended
            || state.ActivationState != "Active"
            || administrator != (state.AccountKind == "Admin")
            || (trial && state.AccountKind != "Learner")
            || (teacherOnly && state.AccountKind != "Teacher")
        )
            throw AccountErrors.InvalidLogin();
    }
}
