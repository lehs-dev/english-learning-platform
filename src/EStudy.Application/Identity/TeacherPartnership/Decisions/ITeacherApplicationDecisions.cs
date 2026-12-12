using TeacherApplicationAggregate = EStudy.Domain.Identity.TeacherApplication;

namespace EStudy.Application.Identity.TeacherPartnership;

public interface ITeacherApplicationDecisions
{
    Task<Guid?> ApplicantAsync(Guid applicationId, CancellationToken ct);
    Task<TeacherApplicationAggregate> LoadAsync(
        Guid applicationId,
        CancellationToken ct
    );
    Task<TeacherDecisionSnapshot?> ReceiptAsync(
        Guid applicationId,
        CancellationToken ct
    );
    Task<bool> RequestExistsAsync(Guid requestId, CancellationToken ct);
    Task<bool> HasSuccessorAsync(Guid applicationId, CancellationToken ct);
    Task<Guid> ApplicationForTeacherAsync(Guid teacherId, CancellationToken ct);
    void AddReceipt(TeacherDecisionSnapshot receipt);
}
