using EStudy.Application.Identity;

namespace EStudy.Application.Identity.TeacherApplications;

public interface IPortalTeacherDecisions
{
    Task DecideAcademicAsync(
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    );
    Task ReissueAcademicAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    );
}
