using EStudy.Application.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

public static class AdminMfaPolicy
{
    public static bool Matches(
        AdminMfaSessionState session,
        MfaSessionIdentity identity,
        long epoch
    ) =>
        session.UserId == identity.UserId
        && session.RevokedAt is null
        && session.SecurityStamp == identity.Stamp
        && session.AuthorizationEpoch == epoch;

    public static bool IsEligible(
        AdminMfaAccount? account,
        MfaSessionIdentity identity,
        DateTimeOffset now
    ) =>
        identity.ExpiresAt > now
        && account is not null
        && account.EmailConfirmed
        && account.HasPassword
        && account.SecurityStamp == identity.Stamp
        && !(account.LockoutEnabled && account.LockoutEnd > now)
        && account.AccountKind != "Teacher"
        && account.ActivationState == "Active"
        && account.ActivatedAt is not null
        && !account.IsSuspended;

    public static void RequireOperation(string operation, bool enrolled)
    {
        if (
            operation is not ("Enroll" or "Rotate" or "Verify")
            || (operation == "Enroll" ? enrolled : !enrolled)
        )
            throw new UseCaseException(
                409,
                "identity.mfa_state_changed",
                "Refresh MFA status."
            );
    }

    private const int MaximumFailures = 5;

    private static IEnumerable<DateTimeOffset> RecentFailures(
        IReadOnlyList<DateTimeOffset> failures,
        DateTimeOffset now
    ) => failures.Where(at => at > now.AddMinutes(-5));

    internal static IReadOnlyList<DateTimeOffset> AfterFailure(
        IReadOnlyList<DateTimeOffset> failures,
        DateTimeOffset now
    )
    {
        var recent = RecentFailures(failures, now).ToList();
        if (recent.Count < MaximumFailures)
            recent.Add(now);
        return recent;
    }

    public static void RequireAttemptAvailable(
        IReadOnlyList<DateTimeOffset> failures,
        DateTimeOffset now
    )
    {
        if (RecentFailures(failures, now).Count() >= MaximumFailures)
            throw new UseCaseException(
                429,
                "identity.mfa_rate_limited",
                "Too many attempts. Try again later."
            );
    }

    public static AdminMfaSessionState RequireChallenge(
        AdminMfaSessionState? session,
        MfaSessionIdentity identity,
        long epoch,
        Guid challengeId,
        DateTimeOffset now
    )
    {
        if (
            session is null
            || !Matches(session, identity, epoch)
            || session.ChallengeId != challengeId
            || session.ChallengeExpiresAt is not { } expires
            || expires <= now
        )
            throw new UseCaseException(
                409,
                "identity.mfa_challenge_expired",
                "Start a new MFA challenge."
            );
        return session;
    }

    public static string RequireEnrollmentChallenge(
        AdminMfaSessionState session,
        bool enrolled,
        DateTimeOffset now
    )
    {
        if (
            session.ChallengeKind is not ("Enroll" or "Rotate")
            || session.PasswordVerifiedAt is not { } passwordAt
            || passwordAt + AdminMfaSessionState.ChallengeLifetime <= now
            || session.PendingProtectedSecret is not { } pending
            || (session.ChallengeKind == "Enroll" ? enrolled : !enrolled)
        )
            throw new UseCaseException(
                409,
                "identity.mfa_state_changed",
                "Start a new MFA challenge."
            );
        return pending;
    }

    public static AdminMfaStatus Describe(
        bool enrolled,
        AdminMfaSessionState? session,
        MfaSessionIdentity identity,
        long epoch,
        DateTimeOffset now
    )
    {
        var valid =
            enrolled
            && session is not null
            && Matches(session, identity, epoch)
            && session.ProofIssuedAt is { } issued
            && issued <= now
            && session.ProofExpiresAt is { } expires
            && expires > now
            && expires <= identity.ExpiresAt
            && expires <= issued + AdminMfaSessionState.MaximumProofLifetime;
        return new(
            enrolled,
            valid,
            valid ? session?.ProofExpiresAt : null,
            valid
                && session?.StepUpAt is { } step
                && step <= now
                && step.AddMinutes(5) > now
        );
    }
}
