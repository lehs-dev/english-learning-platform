using EStudy.Application.Identity;

namespace EStudy.Infrastructure.AcademicDemo;

public interface IAcademicTeacherDecisions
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
