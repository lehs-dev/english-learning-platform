namespace EStudy.Application.Identity.Access;

public static class TeacherCredentialPolicy
{
    public static bool HasEligibleCredentials(
        AccountEligibilityState state,
        bool hasPassword,
        string? securityStamp
    ) =>
        state.AccountKind == "Teacher"
        && state.ActivationState == "Active"
        && state.ActivatedAt.HasValue
        && !state.IsSuspended
        && hasPassword
        && !string.IsNullOrWhiteSpace(securityStamp);

    public static bool AllowsGrants(IReadOnlySet<string> grants) =>
        !grants.Contains(Permissions.AdminAccess);
}
