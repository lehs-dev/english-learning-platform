using EStudy.Application.Identity.TeacherApplications;

namespace EStudy.Application.Identity.TeacherPartnership;

public sealed class PortalTeacherDecisionService(
    TeacherApplicationDecisionService decisions,
    TeacherActivationService activation
) : IPortalTeacherDecisions
{
    public Task DecideAcademicAsync(
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    ) => decisions.DecidePortalAsync(applicationId, input, approve, ct);

    public Task ReissueAcademicAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    ) => activation.ReissuePortalAsync(teacherId, input, ct);
}
