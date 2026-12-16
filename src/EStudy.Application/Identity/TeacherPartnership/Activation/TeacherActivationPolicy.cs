using EStudy.Application.Identity.Accounts;

namespace EStudy.Application.Identity.TeacherPartnership;

public static class TeacherActivationPolicy
{
    public static DateTimeOffset Expiry(DateTimeOffset issuedAt) =>
        issuedAt.AddHours(72);

    public static bool Available(
        TeacherActivationGrantSnapshot grant,
        DateTimeOffset now
    ) =>
        grant.ConsumedAt is null
        && grant.RevokedAt is null
        && now >= grant.IssuedAt
        && now < grant.ExpiresAt;

    public static void RequirePending(
        TeacherActivationGrantSnapshot grant,
        AccountAccessSnapshot state,
        TeacherCredentialSnapshot teacher,
        DateTimeOffset now
    )
    {
        if (
            !Available(grant, now)
            || state.ActivationState != "PendingActivation"
            || teacher.HasPassword
        )
            throw TeacherPartnershipErrors.Conflict();
    }

    public static void RequireReplay(
        TeacherActivationGrantSnapshot grant,
        Guid requestId,
        AccountAccessSnapshot state,
        TeacherCredentialSnapshot teacher
    )
    {
        if (
            grant.ConsumedRequestId != requestId
            || state.ActivationState != "Active"
            || !teacher.HasPassword
        )
            throw TeacherPartnershipErrors.Conflict();
    }

    public static void RequireReissueState(
        AccountAccessSnapshot state,
        Guid expectedRevision
    )
    {
        if (
            state.Revision != expectedRevision
            || state.ActivationState != "PendingActivation"
            || state.IsSuspended
        )
            throw TeacherPartnershipErrors.Conflict();
    }

    public static void RequireReissueReplay(
        TeacherActivationGrantSnapshot recorded,
        Guid teacherId,
        Guid actorId,
        string? reason,
        bool allowReplay
    )
    {
        if (
            !allowReplay
            || recorded.TeacherId != teacherId
            || recorded.IssuedBy != actorId
            || recorded.Reason != reason
        )
            throw TeacherPartnershipErrors.Conflict();
    }
}
