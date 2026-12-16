using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Application.Learning;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Engagement;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class TeacherGuidanceSql(StudyDbContext db)
{
    internal const int Size = 20;
    internal DbSet<TeacherOffering> Offerings => db.Set<TeacherOffering>();
    internal DbSet<LearningRelationship> Relations =>
        db.Set<LearningRelationship>();
    internal IQueryable<Guid> OfferingTeachers =>
        TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageOwnTeacherOffering
        );
    internal IQueryable<Guid> RelationshipTeachers =>
        TeacherAccessQuery.EligibleTeachers(
            db,
            Permissions.ManageOwnTeacherRelationships
        );

    // Only active account/epoch relationships occupy seats. The persisted terminal
    // transition is staged by the shared governance epoch writer; epoch checks
    // are an additional fail-closed read barrier.
    internal IQueryable<LearningRelationship> Active =>
        Relations
            .AsNoTracking()
            .Where(r =>
                r.EndedAt == null
                && OfferingTeachers.Contains(r.TeacherId)
                && RelationshipTeachers.Contains(r.TeacherId)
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
                && db.CourseVersions.Any(v =>
                    v.Id == r.CourseVersionId
                    && (
                        v.AuthorId == r.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == r.TeacherId
                                && s.CourseId == v.CourseId
                                && s.Guidance
                            )
                    )
                    && !db.CourseVersions.Any(other =>
                        other.CourseId == v.CourseId
                        && other.AuthorId != v.AuthorId
                    )
                    && Offerings.Any(o =>
                        o.Id == r.OfferingId
                        && o.TeacherId == r.TeacherId
                        && o.CourseId == v.CourseId
                    )
                )
            );

    internal IQueryable<CourseVersion> CurrentVersions =>
        db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                v.Status == PublicationStatus.Published
                && db.Set<PublicationWindow>()
                    .Any(w =>
                        w.CourseId == v.CourseId
                        && w.CourseVersionId == v.Id
                        && w.EndedAt == null
                    )
                && !db.Set<CourseVersionAccessBlock>()
                    .Any(b => b.CourseVersionId == v.Id)
            );

    internal IQueryable<PublicOfferingRow> PublicOffers(
        Guid? profileId = null
    ) =>
        from offering in Offerings.AsNoTracking()
        join profile in TeacherAccessQuery.VisibleProfiles(db)
            on offering.TeacherId equals profile.TeacherId
        join version in CurrentVersions
            on offering.CourseId equals version.CourseId
        where
            offering.IsOpen
            && (!profileId.HasValue || profile.Id == profileId)
            && OfferingTeachers.Contains(offering.TeacherId)
            && RelationshipTeachers.Contains(offering.TeacherId)
            && (
                version.AuthorId == offering.TeacherId
                || db.Set<TeacherCourseScope>()
                    .Any(s =>
                        s.TeacherId == offering.TeacherId
                        && s.CourseId == offering.CourseId
                        && s.Guidance
                    )
            )
            && !db.CourseVersions.Any(v =>
                v.CourseId == offering.CourseId
                && v.AuthorId != version.AuthorId
            )
        select new PublicOfferingRow
        {
            Id = offering.Id,
            ProfileId = profile.Id,
            Title = version.Title,
            Level = version.Level,
            CourseVersionId = version.Id,
            Revision = offering.Revision,
            HasSeat =
                offering.Capacity == null
                || Active.Count(r => r.OfferingId == offering.Id)
                    < offering.Capacity,
        };

    internal IQueryable<OfferingView> Views(
        IQueryable<TeacherOffering> query
    ) =>
        from offering in query
        select new OfferingView(
            offering.Id,
            offering.CourseId,
            db.CourseVersions.Where(v =>
                    v.CourseId == offering.CourseId
                    && (
                        v.AuthorId == offering.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == offering.TeacherId
                                && s.CourseId == offering.CourseId
                                && s.Guidance
                            )
                    )
                )
                .OrderByDescending(v => v.Number)
                .Select(v => v.Title)
                .FirstOrDefault()
                ?? "Unavailable",
            db.CourseVersions.Where(v =>
                    v.CourseId == offering.CourseId
                    && (
                        v.AuthorId == offering.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == offering.TeacherId
                                && s.CourseId == offering.CourseId
                                && s.Guidance
                            )
                    )
                )
                .OrderByDescending(v => v.Number)
                .Select(v => v.Level.ToString())
                .FirstOrDefault()
                ?? "",
            offering.Revision,
            offering.IsOpen,
            offering.Capacity,
            Active.Count(r => r.OfferingId == offering.Id),
            CurrentVersions
                .Where(v =>
                    v.CourseId == offering.CourseId
                    && (
                        v.AuthorId == offering.TeacherId
                        || db.Set<TeacherCourseScope>()
                            .Any(s =>
                                s.TeacherId == offering.TeacherId
                                && s.CourseId == offering.CourseId
                                && s.Guidance
                            )
                    )
                )
                .Select(v => (Guid?)v.Id)
                .SingleOrDefault()
        );

    internal IQueryable<LearningRelationship> ScopedTeacher(Guid teacherId) =>
        Active.Where(r =>
            r.TeacherId == teacherId
            && db.Enrollments.Any(e =>
                e.Id == r.EnrollmentId
                && e.UserId == r.LearnerId
                && e.CourseVersionId == r.CourseVersionId
                && e.Status != EnrollmentStatus.Withdrawn
            )
            && db.CourseVersions.Any(v =>
                v.Id == r.CourseVersionId
                && v.Status == PublicationStatus.Published
                && Offerings.Any(o =>
                    o.Id == r.OfferingId
                    && o.TeacherId == teacherId
                    && o.CourseId == v.CourseId
                )
            )
            && !db.Set<CourseVersionAccessBlock>()
                .Any(b => b.CourseVersionId == r.CourseVersionId)
        );
}
