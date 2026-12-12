using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Media;
using EStudy.Domain.Content;
using EStudy.Domain.Media;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence.Transactions;

namespace EStudy.Infrastructure.Persistence;

internal sealed class SqlStudyMediaUnitOfWork(
    StudyDbContext db,
    CoursePublicationStore publications
) : IStudyMediaUnitOfWork
{
    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(db, ct)
        );

    public Task AcquirePublicationAsync(
        Guid courseId,
        PublicationLock mode,
        CancellationToken ct
    ) => publications.AcquireAsync(courseId, mode, ct);

    public void Remove(VideoAttachment attachment) => db.Remove(attachment);

    public void AddAudit(
        Guid actorId,
        string action,
        Guid targetId,
        DateTimeOffset now,
        Guid correlationId,
        object details
    ) =>
        db.Set<GovernanceAuditLog>()
            .Add(
                new(
                    actorId,
                    action,
                    "Media",
                    targetId,
                    now,
                    correlationId,
                    details
                )
            );

    public async Task SaveAsync(CancellationToken ct) =>
        await db.SaveChangesAsync(ct);
}
