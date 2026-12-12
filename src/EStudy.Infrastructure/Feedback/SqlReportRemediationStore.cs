using EStudy.Application.Common;
using EStudy.Application.Content;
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

internal sealed class SqlReportRemediationStore(StudyDbContext db)
    : IReportRemediationStore
{
    public Task<LearningRelationship?> FindRelationshipAsync(
        Guid relationshipId,
        Guid versionId,
        bool forUpdate,
        CancellationToken ct
    ) =>
        Query<LearningRelationship>(forUpdate)
            .SingleOrDefaultAsync(
                relation =>
                    relation.Id == relationshipId
                    && relation.CourseVersionId == versionId,
                ct
            );

    public Task<TeacherOffering?> FindOfferingAsync(
        LearningRelationship relationship,
        Guid courseId,
        bool forUpdate,
        CancellationToken ct
    ) =>
        Query<TeacherOffering>(forUpdate)
            .SingleOrDefaultAsync(
                offering =>
                    offering.Id == relationship.OfferingId
                    && offering.TeacherId == relationship.TeacherId
                    && offering.CourseId == courseId,
                ct
            );

    public Task<TeacherPublicProfile?> FindProfileAsync(
        Guid teacherId,
        bool forUpdate,
        CancellationToken ct
    ) =>
        Query<TeacherPublicProfile>(forUpdate)
            .SingleOrDefaultAsync(
                profile => profile.TeacherId == teacherId,
                ct
            );

    public Task<RemediationAccountSnapshot?> FindActiveTeacherAsync(
        Guid teacherId,
        CancellationToken ct
    ) =>
        db
            .AccountStates.AsNoTracking()
            .Where(state =>
                state.UserId == teacherId
                && state.AccountKind == "Teacher"
                && state.ActivationState == "Active"
                && !state.IsSuspended
            )
            .Select(state => new RemediationAccountSnapshot(
                state.UserId,
                state.Rev
            ))
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlySet<string>> ReadGrantsAsync(
        Guid userId,
        CancellationToken ct
    ) => await CurrentIdentityGrants.ReadGovernanceAsync(db, userId, ct);

    private IQueryable<T> Query<T>(bool forUpdate)
        where T : class =>
        forUpdate ? db.Set<T>().AsTracking() : db.Set<T>().AsNoTracking();
}
