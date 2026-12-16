using EStudy.Application.Common;

namespace EStudy.Application.Identity.Administration;

public static class AccountSuspensionPolicy
{
    public static void Validate(
        Guid actorId,
        Guid accountId,
        Guid currentRevision,
        Guid expectedRevision,
        bool suspended,
        bool suspend,
        string? reason
    )
    {
        if (actorId == Guid.Empty || actorId == accountId)
            throw new UseCaseException(
                403,
                "identity.self_management",
                "Self suspension or reinstatement is not allowed."
            );
        if (currentRevision != expectedRevision)
            throw new UseCaseException(
                409,
                "identity.stale_revision",
                "Refresh the account and retry."
            );
        if ((reason?.Trim() ?? string.Empty).Length is < 1 or > 1000)
            throw new UseCaseException(
                400,
                "identity.reason_required",
                "A reason of 1–1000 characters is required."
            );
        if (suspended == suspend)
            throw new UseCaseException(
                409,
                "identity.account_state_conflict",
                "Account already has the requested suspension state."
            );
    }
}
