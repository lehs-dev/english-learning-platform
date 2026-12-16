using EStudy.Application.Identity;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherAssignmentQueries
{
    // Public profile visibility is not an existing relationship's authority.
    internal static IQueryable<LearningRelationship> Consent(StudyDbContext db)
    {
        var offeringTeachers = TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageOwnTeacherOffering
        );
        var relationshipTeachers = TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageOwnTeacherRelationships
        );
        var assignmentTeachers = TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageScopedTeacherAssignments
        );
        return db.Set<LearningRelationship>()
            .AsNoTracking()
            .Where(r =>
                r.EndedAt == null
                && offeringTeachers.Contains(r.TeacherId)
                && relationshipTeachers.Contains(r.TeacherId)
                && assignmentTeachers.Contains(r.TeacherId)
                && (
                    db.Set<AccountGovernanceState>()
                        .Where(s => s.UserId == r.TeacherId)
                        .Select(s => (long?)s.AuthorizationEpoch)
                        .FirstOrDefault()
                    ?? 0
                ) == r.TeacherEpochAtActivation
                && (
                    db.Set<AccountGovernanceState>()
                        .Where(s => s.UserId == r.LearnerId)
                        .Select(s => (long?)s.AuthorizationEpoch)
                        .FirstOrDefault()
                    ?? 0
                ) == r.LearnerEpochAtActivation
                && db.AccountStates.Any(s =>
                    s.UserId == r.LearnerId
                    && s.AccountKind == "Learner"
                    && s.ActivationState == "Active"
                    && !s.IsSuspended
                )
                && db.Enrollments.Any(e =>
                    e.Id == r.EnrollmentId
                    && e.UserId == r.LearnerId
                    && e.CourseVersionId == r.CourseVersionId
                    && e.Status != EnrollmentStatus.Withdrawn
                )
                && db.CourseVersions.Any(v =>
                    v.Id == r.CourseVersionId
                    && v.Status == PublicationStatus.Published
                    && (
                        v.AuthorId == r.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(scope =>
                                scope.TeacherId == r.TeacherId
                                && scope.CourseId == v.CourseId
                                && scope.Guidance
                            )
                    )
                    && !db.CourseVersions.Any(other =>
                        other.CourseId == v.CourseId
                        && other.AuthorId != v.AuthorId
                    )
                    && db.Set<TeacherOffering>()
                        .Any(o =>
                            o.Id == r.OfferingId
                            && o.TeacherId == r.TeacherId
                            && o.CourseId == v.CourseId
                        )
                )
            );
    }

    internal static IQueryable<LearningRelationship> Active(
        StudyDbContext db
    ) =>
        Consent(db)
            .Where(r =>
                !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == r.CourseVersionId)
            );

    internal static IQueryable<TeacherAssignment> Own(
        StudyDbContext db,
        Guid learnerId
    ) =>
        db.Set<TeacherAssignment>()
            .AsNoTracking()
            .Where(a =>
                db.Set<LearningRelationship>()
                    .Any(r =>
                        r.Id == a.RelationshipId && r.LearnerId == learnerId
                    )
            );

    // Own historical facts survive a terminal relationship. Inconsistent active
    // epochs fail closed; never attribute post-end or pre-assignment learning.
    internal static IQueryable<TeacherAssignmentFact> Facts(
        StudyDbContext db,
        IQueryable<TeacherAssignment> assignments
    )
    {
        var consent = Consent(db);
        return from a in assignments
            join relation in db.Set<LearningRelationship>().AsNoTracking()
                on a.RelationshipId equals relation.Id
            join s in db.Sessions.AsNoTracking()
                on a.EnrollmentId equals s.EnrollmentId
            where
                (
                    relation.EndedAt != null
                    || consent.Any(r => r.Id == relation.Id)
                )
                && s.CourseVersionId == a.CourseVersionId
                && s.LessonId == a.LessonId
                && s.StartedAt >= a.AssignedAt
                && s.StartedAt >= relation.ActivatedAt
                && s.Status == SessionStatus.Completed
                && s.Completion != null
                && s.CompletedAt != null
                && (!a.RequirePass || s.Completion.Passed == true)
                && (
                    relation.EndedAt == null || s.CompletedAt < relation.EndedAt
                )
                && (a.CancelledAt == null || s.CompletedAt < a.CancelledAt)
            select new TeacherAssignmentFact
            {
                AssignmentId = a.Id,
                SessionId = s.Id,
                CompletedAt = s.CompletedAt!.Value,
            };
    }
}
