using System.Text.Json;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Learning.TeacherGuidanceTestContext;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Learning;

internal static class TeacherGuidanceCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Teacher-guidance characterization",
            (
                "Offering writes retain security, caller and publication lock order",
                OfferingLockOrder
            ),
            (
                "Expired or revoked teacher authority fails before publication access",
                RevokedAuthority
            ),
            (
                "Guidance input validation occurs before opening a transaction",
                ValidationBeforeTransaction
            ),
            (
                "Assignment access is rechecked after study-day and publication locks",
                AssignmentAccessOrder
            ),
            (
                "Assignment replay is normalized and a changed payload conflicts without another write",
                AssignmentReplay
            ),
            (
                "Predecessor revision is validated before assignment replay",
                PredecessorBeforeReplay
            ),
            (
                "Failed assignment persistence disposes without commit and retains the audit contract",
                FailedAssignmentSave
            ),
            (
                "Feedback requires completed work before a revision can change",
                AssignmentFeedback
            ),
            (
                "Join replay verifies consent payload before touching offering or enrollment",
                JoinReplay
            )
        );

    private static (
        TeacherGuidanceTestContext Context,
        InMemoryTeacherOfferings Offerings,
        InMemoryTeacherAssignments Assignments,
        LearningRelationship Relationship,
        TeacherGuidanceService Service
    ) Create()
    {
        var context = new TeacherGuidanceTestContext();
        var offering = Offering();
        var relationship = Relationship(offering);
        var offeringStore = new InMemoryTeacherOfferings(context);
        var assignmentStore = new InMemoryTeacherAssignments(
            context,
            relationship
        );
        var relationshipStore = new InMemoryGuidedRelationships(
            context,
            relationship
        );
        var clock = new TestClock(Now);
        var offerings = new TeacherOfferingService(
            offeringStore,
            context,
            context,
            context.Access,
            clock
        );
        // Enrollment is unavailable in this fixture: join replay must never invoke it.
        var relationships = new GuidedRelationshipService(
            relationshipStore,
            offeringStore,
            context,
            context,
            context.Access,
            null!,
            clock
        );
        var assignments = new TeacherAssignmentService(
            assignmentStore,
            context,
            context.Access,
            clock
        );
        return (
            context,
            offeringStore,
            assignmentStore,
            relationship,
            new(offerings, relationships, assignments)
        );
    }

    private static AssignmentInput Request(LearningRelationship relationship) =>
        new(
            TeacherId,
            relationship.Revision,
            Guid.NewGuid(),
            Guid.NewGuid(),
            "Read the lesson",
            Now.AddDays(1)
        );

    private static string LockEvents(TeacherGuidanceTestContext context) =>
        string.Join(
            ',',
            context.Events.Where(item =>
                item
                    is "security"
                        or "authority"
                        or "study-day"
                        or "publication:Shared"
                        or "publication:Exclusive"
                        or "active-recheck"
                        or "commit"
            )
        );

    private static async Task OfferingLockOrder()
    {
        var (context, offerings, _, _, service) = Create();
        var result = await service.SaveOfferingAsync(
            null,
            new(TeacherId, CourseId, null, true, 5),
            default
        );
        Equal(
            "security,authority,publication:Shared,commit",
            LockEvents(context)
        );
        Equal(1, offerings.Adds);
        Equal(1, context.Saves);
        Equal(1, context.Commits);
        Equal("teachers.offering.create", context.Audits.Single().Action);
        Equal(result.Revision, context.Audits.Single().Revision);
        Equal(true, context.Transaction!.Disposed);
    }

    private static async Task RevokedAuthority()
    {
        var (context, _, _, _, service) = Create();
        context.Expired = true;
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            service.SaveOfferingAsync(
                null,
                new(TeacherId, CourseId, null, true, 5),
                default
            )
        );
        Equal("security,authority", LockEvents(context));
        Equal(false, context.Events.Contains("stamp"));
        Equal(true, context.Transaction!.Disposed);
        context.Events.Clear();
        context.Expired = false;
        context.Eligible = false;
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            service.SaveOfferingAsync(
                null,
                new(TeacherId, CourseId, null, true, 5),
                default
            )
        );
        Equal("security,authority", LockEvents(context));
        Equal(0, context.Saves);
    }

    private static async Task ValidationBeforeTransaction()
    {
        var (context, _, _, relationship, service) = Create();
        await UseCaseErrorAsync(400, "guided.invalid_offering", () =>
            service.SaveOfferingAsync(
                null,
                new(TeacherId, CourseId, null, true, 0),
                default
            )
        );
        await UseCaseErrorAsync(400, "guided.invalid_assignment", () =>
            service.AssignAsync(
                relationship.Id,
                Request(relationship) with
                {
                    Instructions = " ",
                },
                default
            )
        );
        Equal(0, context.Events.Count);
    }

    private static async Task AssignmentAccessOrder()
    {
        var (context, _, assignments, relationship, service) = Create();
        assignments.ActiveAfterLock = false;
        await UseCaseErrorAsync(404, "guided.not_found", () =>
            service.AssignAsync(relationship.Id, Request(relationship), default)
        );
        Equal(
            "security,authority,study-day,publication:Shared,active-recheck",
            LockEvents(context)
        );
        Equal(0, assignments.Adds);
        Equal(0, context.Commits);
        Equal(true, context.Transaction!.Disposed);
    }

    private static async Task AssignmentReplay()
    {
        var (context, _, assignments, relationship, service) = Create();
        var request = Request(relationship);
        assignments.Stored = new(
            request.RequestId,
            relationship,
            relationship.Revision,
            request.LessonId,
            request.Instructions,
            request.DueAt,
            false,
            true,
            null,
            Now
        );
        var first = await service.AssignAsync(
            relationship.Id,
            request with
            {
                Instructions = "  Read the lesson  ",
            },
            default
        );
        Equal(request.RequestId, first.Id);
        Equal(
            "security,authority,study-day,publication:Shared,active-recheck,commit",
            LockEvents(context)
        );
        Equal(0, assignments.Adds);
        Equal(0, context.Saves);
        await UseCaseErrorAsync(409, "guided.request_conflict", () =>
            service.AssignAsync(
                relationship.Id,
                request with
                {
                    Instructions = "Different",
                },
                default
            )
        );
        Equal(1, context.Commits);
        Equal(false, context.Transaction!.Committed);
    }

    private static async Task PredecessorBeforeReplay()
    {
        var (context, _, assignments, relationship, service) = Create();
        var request = Request(relationship);
        var predecessor = new TeacherAssignment(
            Guid.NewGuid(),
            relationship,
            relationship.Revision,
            request.LessonId,
            "Previous",
            null,
            false,
            true,
            null,
            Now.AddMinutes(-10)
        );
        predecessor.Cancel(
            predecessor.Revision,
            Guid.NewGuid(),
            "Rescheduled",
            false,
            Now.AddMinutes(-5)
        );
        assignments.Predecessor = predecessor;
        request = request with
        {
            PreviousAssignmentId = predecessor.Id,
            ExpectedPreviousRevision = Guid.NewGuid(),
        };
        assignments.Stored = new(
            request.RequestId,
            relationship,
            relationship.Revision,
            request.LessonId,
            request.Instructions,
            request.DueAt,
            false,
            true,
            predecessor.Id,
            Now
        );
        await UseCaseErrorAsync(409, "guided.assignment_conflict", () =>
            service.AssignAsync(relationship.Id, request, default)
        );
        Equal(true, context.Events.Contains("predecessor"));
        Equal(false, context.Events.Contains("assignment-replay"));
        Equal(0, context.Commits);
    }

    private static async Task FailedAssignmentSave()
    {
        var (context, _, assignments, relationship, service) = Create();
        context.SaveAccepted = false;
        var request = Request(relationship);
        await UseCaseErrorAsync(409, "guided.conflict", () =>
            service.AssignAsync(relationship.Id, request, default)
        );
        Equal(1, assignments.Adds);
        Equal(1, context.Saves);
        Equal(0, context.Commits);
        Equal(false, context.Transaction!.Committed);
        Equal(true, context.Transaction.Disposed);
        var audit = context.Audits.Single();
        Equal("teachers.assignment.create", audit.Action);
        Equal(request.RequestId, audit.Target);
        using var details = JsonDocument.Parse(
            JsonSerializer.Serialize(audit.Details)
        );
        Equal(4, details.RootElement.EnumerateObject().Count());
        Equal(
            relationship.Id,
            details.RootElement.GetProperty("relationshipId").GetGuid()
        );
        Equal(false, details.RootElement.TryGetProperty("instructions", out _));
    }

    private static async Task AssignmentFeedback()
    {
        var (context, _, assignments, relationship, service) = Create();
        var request = Request(relationship);
        assignments.Stored = new(
            request.RequestId,
            relationship,
            relationship.Revision,
            request.LessonId,
            request.Instructions,
            request.DueAt,
            false,
            true,
            null,
            Now
        );
        var revision = assignments.Stored.Revision;
        await UseCaseErrorAsync(409, "guided.assignment_conflict", () =>
            service.ChangeAssignmentAsync(
                relationship.Id,
                request.RequestId,
                new(TeacherId, revision, "Reviewed"),
                true,
                default
            )
        );
        Equal(revision, assignments.Stored.Revision);
        Equal(0, context.Saves);
        assignments.Completed = true;
        var result = await service.ChangeAssignmentAsync(
            relationship.Id,
            request.RequestId,
            new(TeacherId, revision, " Reviewed "),
            true,
            default
        );
        Equal("Reviewed", result.Feedback);
        Equal("teachers.assignment.feedback", context.Audits.Single().Action);
        Equal(1, context.Commits);
    }

    private static async Task JoinReplay()
    {
        var (context, _, _, relationship, service) = Create();
        context.Current = new(LearnerId, new HashSet<string>(), "Learner");
        var request = new GuidedJoinInput(
            LearnerId,
            relationship.CourseVersionId,
            relationship.OfferingRevisionAtJoin,
            relationship.JoinRequestId,
            true,
            LearningRelationship.SharingPolicy,
            " Learner alias "
        );
        var receipt = await service.JoinAsync(
            relationship.OfferingId,
            request,
            default
        );
        Equal(relationship.Id, receipt.RelationshipId);
        Equal("security,authority,study-day,commit", LockEvents(context));
        Equal(0, context.Saves);
        await UseCaseErrorAsync(409, "guided.request_conflict", () =>
            service.JoinAsync(
                relationship.OfferingId,
                request with
                {
                    Alias = "Changed alias",
                },
                default
            )
        );
        Equal(1, context.Commits);
        Equal(false, context.Transaction!.Committed);
        Equal(true, context.Transaction.Disposed);
    }
}
