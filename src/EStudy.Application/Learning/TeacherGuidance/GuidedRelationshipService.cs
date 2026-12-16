using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;
using static EStudy.Application.Learning.TeacherGuidanceErrors;

namespace EStudy.Application.Learning;

public sealed class GuidedRelationshipService(
    IGuidedRelationshipStore relationships,
    ITeacherOfferingStore offerings,
    ITeacherGuidanceUnitOfWork changes,
    ITeacherGuidanceIdentity identity,
    TeacherGuidanceAccess access,
    EnrollmentService enrollments,
    TimeProvider clock
)
{
    public async Task<GuidedPage<TransferChoice>> TransferChoicesAsync(
        Guid relationshipId,
        int page,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireLearnerAsync(ct);
        await changes.AcquireStudyDayAsync(actor.Id, ct);
        var previous = await TransferSourceAsync(relationshipId, actor.Id, ct);
        var pinned = await relationships.ReadCourseAsync(
            previous.CourseVersionId,
            ct
        );
        await changes.AcquirePublicationAsync(
            pinned.CourseId,
            PublicationLock.Shared,
            ct
        );
        previous = await TransferSourceAsync(relationshipId, actor.Id, ct);
        var result = await relationships.ReadTransferChoicesAsync(
            pinned,
            previous.TeacherId,
            page,
            ct
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<GuidedJoinReceipt> JoinAsync(
        Guid offeringId,
        GuidedJoinInput request,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireLearnerAsync(ct);
        ExpectAccount(actor.Id, request.ExpectedAccountId);
        await changes.AcquireStudyDayAsync(actor.Id, ct);
        var replay = await relationships.FindJoinReplayAsync(
            request.RequestId,
            ct
        );
        if (replay is not null)
        {
            if (
                replay.LearnerId != actor.Id
                || replay.OfferingId != offeringId
                || replay.CourseVersionId != request.ExpectedCourseVersionId
                || replay.OfferingRevisionAtJoin
                    != request.ExpectedOfferingRevision
                || replay.SharingPolicyVersion != request.SharingPolicyVersion
                || replay.Alias != request.Alias
                || replay.TransferFromRelationshipId
                    != request.PreviousRelationshipId
                || replay.TransferFromRevision
                    != request.ExpectedPreviousRevision
            )
                throw Conflict("guided.request_conflict");
            await transaction.CommitAsync(ct);
            return Receipt(replay);
        }
        var offering = await offerings.FindAsync(offeringId, ct)
            ?? throw Missing();
        // The exclusive publication lock serializes guided and self-enrollment.
        await changes.AcquirePublicationAsync(
            offering.CourseId,
            PublicationLock.Exclusive,
            ct
        );
        var published = await offerings.FindPublicAsync(offeringId, ct)
            ?? throw Missing();
        if (
            published.Revision != request.ExpectedOfferingRevision
            || (
                request.PreviousRelationshipId is null
                && published.CourseVersionId != request.ExpectedCourseVersionId
            )
        )
            throw Conflict("guided.stale_offering");
        LearningRelationship? previous = null;
        if (request.PreviousRelationshipId is Guid sourceId)
        {
            previous = await TransferSourceAsync(sourceId, actor.Id, ct);
            if (
                previous.Revision != request.ExpectedPreviousRevision
                || previous.CourseVersionId != request.ExpectedCourseVersionId
            )
                throw Conflict("guided.transfer_source_changed");
            if (
                previous.TeacherId == offering.TeacherId
                || !await relationships.IsVersionOfCourseAsync(
                    previous.CourseVersionId,
                    offering.CourseId,
                    ct
                )
            )
                throw Missing();
        }
        if (!published.HasSeat)
            throw Conflict("guided.capacity_full");
        var profileName = await offerings.ReadTeacherNameAsync(
            offering.TeacherId,
            ct
        );
        var enrollmentId = previous?.EnrollmentId
            ?? (
                await enrollments.EnrollAsync(
                    actor,
                    published.CourseVersionId,
                    ct,
                    actor.Id
                )
            ).Id;
        var enrollment = await relationships.ReadEnrollmentAsync(
            enrollmentId,
            actor.Id,
            ct
        );
        if (enrollment.Status == EnrollmentStatus.Withdrawn)
            throw Conflict("guided.enrollment_withdrawn");
        var old = await relationships.FindOpenAsync(enrollment.Id, ct);
        if (old is not null)
        {
            if (await relationships.IsActiveAsync(old.Id, ct))
                throw Conflict("guided.relationship_exists");
            old.Revoke(Guid.NewGuid(), clock.GetUtcNow());
            changes.AddAudit(
                null,
                "teachers.relationship.revoke",
                "LearningRelationship",
                old.Id,
                old.Revision,
                new { reason = "authorization_changed" },
                clock.GetUtcNow()
            );
            if (!await changes.TrySaveAsync(ct))
                throw Conflict();
        }
        var relationship = new LearningRelationship(
            Guid.NewGuid(),
            offering,
            enrollment,
            request.ExpectedOfferingRevision,
            request.RequestId,
            request.Alias!,
            profileName,
            await identity.ReadAuthorizationEpochAsync(offering.TeacherId, ct),
            await identity.ReadAuthorizationEpochAsync(actor.Id, ct),
            clock.GetUtcNow(),
            previous
        );
        relationships.Add(relationship);
        changes.AddAudit(
            actor.Id,
            previous is null
                ? "teachers.relationship.join"
                : "teachers.relationship.transfer",
            "LearningRelationship",
            relationship.Id,
            request.RequestId,
            new
            {
                offeringId,
                enrollmentId = enrollment.Id,
                courseVersionId = enrollment.CourseVersionId,
                policy = relationship.SharingPolicyVersion,
                previousRelationshipId = previous?.Id,
                previousRevision = previous?.Revision,
            },
            clock.GetUtcNow()
        );
        if (!await changes.TrySaveAsync(ct))
            throw Conflict();
        await transaction.CommitAsync(ct);
        return Receipt(relationship);
    }

    public async Task<
        GuidedPage<GuidedRelationshipView>
    > LearnerRelationshipsAsync(int page, CancellationToken ct)
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireLearnerAsync(ct);
        var result = await relationships.ReadLearnerPageAsync(
            actor.Id,
            page,
            ct
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<
        GuidedPage<GuidedRelationshipView>
    > TeacherRelationshipsAsync(int page, CancellationToken ct)
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireTeacherAsync(
            Permissions.ManageOwnTeacherRelationships,
            ct
        );
        var result = await relationships.ReadTeacherPageAsync(
            actor.Id,
            page,
            ct
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<ScopedTeacherProgress> TeacherProgressAsync(
        Guid relationshipId,
        int page,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireTeacherAsync(
            Permissions.ReadScopedTeacherProgress,
            ct
        );
        var relationship = await relationships.FindScopedAsync(
            relationshipId,
            actor.Id,
            ct
        ) ?? throw Missing();
        await changes.AcquireStudyDayAsync(relationship.LearnerId, ct);
        var course = await relationships.ReadCourseAsync(
            relationship.CourseVersionId,
            ct
        );
        await changes.AcquirePublicationAsync(
            course.CourseId,
            PublicationLock.Shared,
            ct
        );
        if (!await relationships.IsScopedAsync(relationship.Id, actor.Id, ct))
            throw Missing();
        var result = await relationships.ReadProgressAsync(
            relationship,
            course.Title,
            page,
            ct
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<GuidedRelationshipView> EndAsync(
        Guid relationshipId,
        GuidedEndInput request,
        bool teacher,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = teacher
            ? await access.RequireTeacherAsync(
                Permissions.ManageOwnTeacherRelationships,
                ct
            )
            : await access.RequireLearnerAsync(ct);
        ExpectAccount(actor.Id, request.ExpectedAccountId);
        var relationship = await relationships.FindOwnedAsync(
            relationshipId,
            actor.Id,
            teacher,
            ct
        ) ?? throw Missing();
        await changes.AcquireStudyDayAsync(relationship.LearnerId, ct);
        if (teacher && !await relationships.IsActiveAsync(relationshipId, ct))
            throw Missing();
        Change(() =>
            relationship.End(
                request.ExpectedRevision,
                Guid.NewGuid(),
                actor.Id,
                request.Reason,
                clock.GetUtcNow()
            )
        );
        changes.AddAudit(
            actor.Id,
            "teachers.relationship.end",
            "LearningRelationship",
            relationship.Id,
            relationship.Revision,
            new
            {
                revision = relationship.Revision,
                kind = relationship.EndKind,
            },
            clock.GetUtcNow()
        );
        if (!await changes.TrySaveAsync(ct))
            throw Conflict();
        var result = await relationships.ReadViewAsync(relationship, ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    private async Task<LearningRelationship> TransferSourceAsync(
        Guid relationshipId,
        Guid learnerId,
        CancellationToken ct
    )
    {
        var previous = await relationships.FindForLearnerAsync(
            relationshipId,
            learnerId,
            ct
        ) ?? throw Missing();
        if (
            previous.EndedAt is null
            || await relationships.HasTransferSuccessorAsync(previous, ct)
        )
            throw Conflict("guided.transfer_source_changed");
        if (
            !await relationships.IsEnrollmentAvailableAsync(
                previous.EnrollmentId,
                learnerId,
                previous.CourseVersionId,
                ct
            )
            || !await relationships.IsPublishedVersionAvailableAsync(
                previous.CourseVersionId,
                ct
            )
        )
            throw Missing();
        return previous;
    }

    private static GuidedJoinReceipt Receipt(
        LearningRelationship relationship
    ) =>
        new(
            relationship.Id,
            relationship.EnrollmentId,
            relationship.CourseVersionId
        );
}
