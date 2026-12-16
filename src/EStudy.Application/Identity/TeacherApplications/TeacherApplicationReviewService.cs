using EStudy.Application.Identity.Administration;
using EStudy.Application.SelfStudy;

namespace EStudy.Application.Identity.TeacherApplications;

public sealed class TeacherApplicationReviewService(
    IPortalTeacherDecisions decisions
) : ITeacherApplicationReview
{
    public Task DecideAsync(
        Guid administratorId,
        Guid applicationId,
        DecideTeacherApplicationRequest request,
        CancellationToken cancellationToken
    )
    {
        var reason = request.Approve ? null : request.Reason?.Trim();
        var requestId = request.RequestId ?? request.Revision;
        if (request.Revision == Guid.Empty || requestId == Guid.Empty)
            throw SelfStudyErrors.Invalid(
                "Thiếu phiên bản hồ sơ hoặc mã yêu cầu."
            );
        if (!request.Approve && reason is not { Length: >= 1 and <= 1000 })
            throw SelfStudyErrors.Invalid(
                "Lý do từ chối phải có từ 1 đến 1.000 ký tự."
            );
        return decisions.DecideAcademicAsync(
            applicationId,
            new(administratorId, request.Revision, requestId, reason),
            request.Approve,
            cancellationToken
        );
    }
}
