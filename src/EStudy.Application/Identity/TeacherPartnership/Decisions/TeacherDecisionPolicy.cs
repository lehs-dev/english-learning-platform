using EStudy.Domain.Identity;
using TeacherApplicationAggregate = EStudy.Domain.Identity.TeacherApplication;

namespace EStudy.Application.Identity.TeacherPartnership;

public static class TeacherDecisionPolicy
{
    public static void RequireReplay(
        TeacherDecisionSnapshot receipt,
        TeacherApplicationAggregate application,
        Guid actorId,
        TeacherDecisionInput input,
        bool approve
    )
    {
        if (
            receipt.RequestId != input.RequestId
            || receipt.ExpectedRevision != input.ExpectedRevision
            || receipt.ActorId != actorId
            || receipt.TeacherId.HasValue != approve
            || application.DecisionReason != input.Reason
        )
            throw TeacherPartnershipErrors.Conflict();
    }

    public static bool IsLegacyApproval(
        TeacherApplicationAggregate application,
        bool approve,
        bool recoverLegacyApproval
    ) =>
        recoverLegacyApproval
        && approve
        && application.Status == TeacherApplicationStatus.Approved;

    public static void RequireDecision(
        TeacherApplicationAggregate application,
        Guid revision,
        bool legacyApproval
    )
    {
        if (
            (
                !legacyApproval
                && application.Status != TeacherApplicationStatus.Pending
            )
            || application.Rev != revision
        )
            throw TeacherPartnershipErrors.Conflict();
    }

    public static string LegacyDisplayName(string name) =>
        name.Length <= 40
            ? name
            : name[..(char.IsHighSurrogate(name[39]) ? 39 : 40)];
}
