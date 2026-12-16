namespace EStudy.Application.Identity.Access;

public static class AccountEligibilityPolicy
{
    public static bool AllowsEmailSignIn(AccountEligibilityState? state) =>
        state is null
        || !state.IsSuspended
            && state.ActivationState == "Active"
            && state.AccountKind != "Teacher";

    public static bool AllowsCurrentActor(
        IdentityCredentialSnapshot credentials,
        AccountEligibilityState? state
    ) =>
        credentials.EmailConfirmed
        && (
            state is null
            || !state.IsSuspended && state.ActivationState == "Active"
        );

    public static bool AllowsLearnerConfirmation(
        AccountEligibilityState? state
    ) => state is null || !state.IsSuspended && state.AccountKind == "Learner";

    public static bool AllowsLearnerPasswordReset(
        AccountEligibilityState? state
    ) =>
        state is null
        || !state.IsSuspended
            && state.ActivationState == "Active"
            && state.AccountKind == "Learner";
}
