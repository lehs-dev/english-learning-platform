using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Engagement;
using EStudy.Application.Feedback;
using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Feedback;

internal sealed class SqlFeedbackUnitOfWork(
    StudyDbContext db,
    IStudyDayTransactions studyDays,
    CoursePublicationStore publications
) : IFeedbackUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public Task AcquireStudyDayAsync(Guid learnerId, CancellationToken ct) =>
        studyDays.AcquireAsync(learnerId, ct);

    public Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    ) => publications.AcquireAsync(courseId, mode, ct);

    public void AddAudit(FeedbackAuditEntry entry) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    entry.ActorId,
                    entry.Action,
                    entry.TargetType,
                    entry.TargetId,
                    entry.OccurredAt,
                    entry.Revision,
                    entry.Details
                )
            );

    public async Task SaveAsync(CancellationToken ct) =>
        await db.SaveChangesAsync(ct);
}
