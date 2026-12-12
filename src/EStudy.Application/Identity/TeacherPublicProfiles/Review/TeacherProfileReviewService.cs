using EStudy.Application.Common;
using EStudy.Domain.Common;
using EStudy.Domain.Identity;

namespace EStudy.Application.Identity;

using static TeacherProfileErrors;

public sealed class TeacherProfileReviewService(
    ITeacherProfileRepository profiles,
    ITeacherProfileQueries queries,
    ITeacherProfileIdentity identity,
    ITeacherProfileUnitOfWork unitOfWork,
    TeacherProfileAccess access,
    TimeProvider clock
)
{
    public async Task<TeacherProfilePage<TeacherProfileView>> QueueAsync(
        int page,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await access.RequireReviewerAsync(false, ct);
        var result = await queries.QueueAsync(actor, page, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<TeacherProfileView> DetailAsync(
        Guid id,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await access.RequireReviewerAsync(false, ct);
        var profile = await queries.FindReviewableAsync(actor, id, false, ct)
            ?? throw Missing();
        var result = await queries.ViewAsync(profile, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<TeacherProfileView> DecideAsync(
        Guid id,
        TeacherProfileDecision input,
        CancellationToken ct
    )
    {
        await using var tx = await unitOfWork.BeginAsync(ct);
        var actor = await access.RequireReviewerAsync(true, ct);
        Expect(actor, input.ExpectedAccountId);
        // The eligibility query composes no-tracking subqueries. Keep it read-only;
        // load the scoped aggregate separately for mutation under the same lock.
        if (!await queries.IsReviewableAsync(actor, id, ct))
            throw Missing();
        var profile = await profiles.LoadAsync(id, true, ct);
        var outcome = input.Outcome switch
        {
            "Approve" => TeacherProfileStatus.Approved,
            "Reject" => TeacherProfileStatus.Rejected,
            "Return" => TeacherProfileStatus.Returned,
            _ => throw new UseCaseException(
                400,
                "teacher_profile.invalid_decision",
                "Invalid decision."
            ),
        };
        var epoch = await identity.ReadAuthorizationEpochAsync(
            profile.TeacherId,
            ct
        );
        TeacherProfileSnapshot snapshot;
        try
        {
            snapshot = profile.Decide(
                input.ExpectedRevision,
                Guid.NewGuid(),
                actor,
                outcome,
                input.Reason,
                epoch,
                clock.GetUtcNow()
            );
        }
        catch (DomainException ex)
        {
            throw Translate(ex);
        }
        profiles.AddDecisionSnapshot(profile, snapshot, input.ExpectedRevision);
        unitOfWork.AddAudit(
            actor,
            "teachers.profile." + input.Outcome.ToLowerInvariant(),
            profile,
            clock.GetUtcNow()
        );
        if (!await unitOfWork.TrySaveAsync(ct))
            throw Conflict();
        // Re-read actual SQL state before the outer transaction commits.
        var persisted = await profiles.LoadAsync(id, false, ct);
        if (
            persisted.Revision != snapshot.Id
            || persisted.Status != outcome
            || (
                outcome == TeacherProfileStatus.Approved
                && (
                    persisted.ApprovedSnapshotId != snapshot.Id
                    || persisted.VisibleEpoch != epoch
                )
            )
        )
            throw new InvalidOperationException(
                "Profile decision transition did not persist."
            );
        var result = await queries.ViewAsync(persisted, ct);
        await tx.CommitAsync(ct);
        return result;
    }
}
