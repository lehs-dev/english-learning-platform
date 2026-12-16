using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Learning;
using static EStudy.Application.Learning.TeacherGuidanceErrors;

namespace EStudy.Application.Learning;

public sealed class TeacherAssignmentService(
    ITeacherAssignmentStore assignments,
    ITeacherGuidanceUnitOfWork changes,
    TeacherGuidanceAccess access,
    TimeProvider clock
)
{
    public async Task<GuidedPage<AssignmentView>> AssignmentsAsync(
        Guid relationshipId,
        int page,
        bool teacher,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = teacher
            ? await access.RequireTeacherAsync(
                Permissions.ManageScopedTeacherAssignments,
                ct
            )
            : await access.RequireLearnerAsync(ct);
        var relationship = await RequireRelationshipAsync(
            relationshipId,
            actor.Id,
            teacher,
            ct
        );
        var result = await assignments.ReadPageAsync(
            relationship,
            page,
            teacher,
            ct
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task<AssignmentView> AssignAsync(
        Guid relationshipId,
        AssignmentInput request,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireTeacherAsync(
            Permissions.ManageScopedTeacherAssignments,
            ct
        );
        ExpectAccount(actor.Id, request.ExpectedAccountId);
        var relationship = await RequireRelationshipAsync(
            relationshipId,
            actor.Id,
            true,
            ct
        );
        if (relationship.Revision != request.ExpectedRelationshipRevision)
            throw Conflict("guided.assignment_conflict");
        if (request.PreviousAssignmentId is Guid previousId)
        {
            var predecessor = await assignments.FindPredecessorAsync(
                previousId,
                relationship.Id,
                request.LessonId,
                ct
            );
            if (
                predecessor is null
                || predecessor.CancelledAt is null
                || predecessor.Revision != request.ExpectedPreviousRevision
            )
                throw Conflict("guided.assignment_conflict");
        }
        var replay = await assignments.FindReplayAsync(request.RequestId, ct);
        if (replay is not null)
        {
            if (
                !replay.MatchesRequest(
                    relationship.Id,
                    request.ExpectedRelationshipRevision,
                    request.LessonId,
                    request.Instructions,
                    request.DueAt,
                    request.RequirePass,
                    request.PreviousAssignmentId
                )
            )
                throw Conflict("guided.request_conflict");
            var result = await assignments.ReadViewAsync(
                relationship,
                replay,
                true,
                ct
            );
            await transaction.CommitAsync(ct);
            return result;
        }
        if (
            await assignments.ExistsAsync(
                relationship.Id,
                request.LessonId,
                request.PreviousAssignmentId,
                ct
            )
        )
            throw Conflict("guided.assignment_conflict");
        if (
            !await assignments.LessonExistsAsync(
                request.LessonId,
                relationship.CourseVersionId,
                ct
            )
        )
            throw Missing();
        var scored = await assignments.LessonHasExerciseAsync(
            request.LessonId,
            ct
        );
        TeacherAssignment assignment = null!;
        Change(() =>
            assignment = new(
                request.RequestId,
                relationship,
                request.ExpectedRelationshipRevision,
                request.LessonId,
                request.Instructions,
                request.DueAt,
                request.RequirePass,
                scored,
                request.PreviousAssignmentId,
                clock.GetUtcNow()
            )
        );
        assignments.Add(assignment);
        changes.AddAudit(
            actor.Id,
            "teachers.assignment.create",
            "TeacherAssignment",
            assignment.Id,
            assignment.Revision,
            new
            {
                relationshipId,
                lessonId = assignment.LessonId,
                previousAssignmentId = assignment.PreviousAssignmentId,
                requirePass = assignment.RequirePass,
            },
            clock.GetUtcNow()
        );
        if (!await changes.TrySaveAsync(ct))
            throw Conflict();
        var view = await assignments.ReadViewAsync(
            relationship,
            assignment,
            true,
            ct
        );
        await transaction.CommitAsync(ct);
        return view;
    }

    public async Task<AssignmentView> ChangeAssignmentAsync(
        Guid relationshipId,
        Guid assignmentId,
        AssignmentChangeInput request,
        bool feedback,
        CancellationToken ct
    )
    {
        await using var transaction = await changes.BeginAsync(ct);
        var actor = await access.RequireTeacherAsync(
            Permissions.ManageScopedTeacherAssignments,
            ct
        );
        ExpectAccount(actor.Id, request.ExpectedAccountId);
        var relationship = await RequireRelationshipAsync(
            relationshipId,
            actor.Id,
            true,
            ct
        );
        var assignment = await assignments.FindOwnedAsync(
            assignmentId,
            relationship.Id,
            ct
        ) ?? throw Missing();
        var completed = await assignments.HasCompletionAsync(assignment.Id, ct);
        var now = clock.GetUtcNow();
        if (feedback)
            Change(() =>
                assignment.GiveFeedback(
                    request.ExpectedRevision,
                    Guid.NewGuid(),
                    request.Text,
                    completed,
                    now
                )
            );
        else
            Change(() =>
                assignment.Cancel(
                    request.ExpectedRevision,
                    Guid.NewGuid(),
                    request.Text,
                    completed,
                    now
                )
            );
        changes.AddAudit(
            actor.Id,
            feedback
                ? "teachers.assignment.feedback"
                : "teachers.assignment.cancel",
            "TeacherAssignment",
            assignment.Id,
            assignment.Revision,
            new { relationshipId, revision = assignment.Revision },
            clock.GetUtcNow()
        );
        if (!await changes.TrySaveAsync(ct))
            throw Conflict();
        var view = await assignments.ReadViewAsync(
            relationship,
            assignment,
            true,
            ct
        );
        await transaction.CommitAsync(ct);
        return view;
    }

    private async Task<LearningRelationship> RequireRelationshipAsync(
        Guid relationshipId,
        Guid actorId,
        bool teacher,
        CancellationToken ct
    )
    {
        var relationship = await assignments.FindRelationshipAsync(
            relationshipId,
            actorId,
            teacher,
            ct
        ) ?? throw Missing();
        await changes.AcquireStudyDayAsync(relationship.LearnerId, ct);
        var courseId = await assignments.ReadCourseIdAsync(
            relationship.CourseVersionId,
            ct
        );
        await changes.AcquirePublicationAsync(
            courseId,
            PublicationLock.Shared,
            ct
        );
        if (
            teacher
            && !await assignments.IsActiveRelationshipAsync(
                relationship.Id,
                actorId,
                ct
            )
        )
            throw Missing();
        return relationship;
    }
}
