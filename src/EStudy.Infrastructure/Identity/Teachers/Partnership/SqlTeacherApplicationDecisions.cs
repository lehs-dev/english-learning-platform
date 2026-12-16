using EStudy.Application.Identity.TeacherPartnership;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity.Teachers.Partnership;

internal sealed class SqlTeacherApplicationDecisions(StudyDbContext db)
    : ITeacherApplicationDecisions
{
    public Task<Guid?> ApplicantAsync(
        Guid applicationId,
        CancellationToken ct
    ) =>
        db.Set<TeacherApplication>()
            .AsNoTracking()
            .Where(application => application.Id == applicationId)
            .Select(application => (Guid?)application.ApplicantLearnerId)
            .SingleOrDefaultAsync(ct);

    public Task<TeacherApplication> LoadAsync(
        Guid applicationId,
        CancellationToken ct
    ) =>
        db.Set<TeacherApplication>()
            .SingleAsync(application => application.Id == applicationId, ct);

    public Task<TeacherDecisionSnapshot?> ReceiptAsync(
        Guid applicationId,
        CancellationToken ct
    ) =>
        db.Set<TeacherDecisionReceipt>()
            .AsNoTracking()
            .Where(receipt => receipt.ApplicationId == applicationId)
            .Select(receipt => new TeacherDecisionSnapshot(
                receipt.ApplicationId,
                receipt.RequestId,
                receipt.ExpectedRevision,
                receipt.Revision,
                receipt.ActorId,
                receipt.TeacherId
            ))
            .SingleOrDefaultAsync(ct);

    public Task<bool> RequestExistsAsync(
        Guid requestId,
        CancellationToken ct
    ) =>
        db.Set<TeacherDecisionReceipt>()
            .AnyAsync(receipt => receipt.RequestId == requestId, ct);

    public Task<bool> HasSuccessorAsync(
        Guid applicationId,
        CancellationToken ct
    ) =>
        db.Set<TeacherApplication>()
            .AnyAsync(
                application =>
                    application.PreviousApplicationId == applicationId,
                ct
            );

    public Task<Guid> ApplicationForTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        db.Set<TeacherDecisionReceipt>()
            .Where(receipt => receipt.TeacherId == teacherId)
            .Select(receipt => receipt.ApplicationId)
            .SingleAsync(ct);

    public void AddReceipt(TeacherDecisionSnapshot receipt) =>
        db.Set<TeacherDecisionReceipt>()
            .Add(
                new(
                    receipt.ApplicationId,
                    receipt.RequestId,
                    receipt.ExpectedRevision,
                    receipt.Revision,
                    receipt.ActorId,
                    receipt.TeacherId
                )
            );
}
