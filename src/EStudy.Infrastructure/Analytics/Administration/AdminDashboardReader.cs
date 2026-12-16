using EStudy.Application.Analytics;
using EStudy.Application.Analytics.Administration;
using EStudy.Application.Identity;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Analytics.Shared;
using EStudy.Infrastructure.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Analytics.Administration;

internal sealed class AdminDashboardReader(StudyDbContext db)
    : IAdminDashboardReader
{
    public Task<AdminAccountRow[]> AccountsAsync(
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        return (
            from state in db.AccountStates.AsNoTracking()
            join user in db.Users.AsNoTracking() on state.UserId equals user.Id
            orderby state.AccountKind, state.DisplayName
            select new AdminAccountRow(
                user.Id,
                user.Email,
                state.DisplayName,
                state.AccountKind,
                state.IsSuspended,
                state.Rev,
                state.ActivationState,
                db.Set<TeacherActivationGrant>()
                    .Where(grant => grant.TeacherId == state.UserId)
                    .Min(grant => (DateTimeOffset?)grant.IssuedAt)
                    ?? state.ActivatedAt,
                user.AccessFailedCount,
                user.LockoutEnabled && user.LockoutEnd > now,
                db.Set<TeacherAccountLink>()
                    .Any(link => link.LearnerId == state.UserId)
                    || db.Set<TeacherApplication>()
                        .Any(application =>
                            application.ApplicantLearnerId == state.UserId
                            && (
                                application.Status
                                    == TeacherApplicationStatus.Pending
                                || application.Status
                                    == TeacherApplicationStatus.Approved
                            )
                        ),
                db.UserRoles.Any(link =>
                    link.UserId == user.Id
                    && db.Roles.Any(role =>
                        role.Id == link.RoleId
                        && (
                            role.Name == PortalRoles.CourseCreator
                            || role.Name == PortalRoles.PartnerTeacher
                        )
                    )
                )
            )
        ).ToArrayAsync(ct);
    }

    public Task<TeacherApplicationRow[]> ApplicationsAsync(CancellationToken ct)
    {
        return db.Set<TeacherApplication>()
            .AsNoTracking()
            .OrderByDescending(a => a.SubmittedAt)
            .Select(a => new TeacherApplicationRow(
                a.Id,
                a.Form.FullName,
                a.Form.Bio,
                a.Form.TeachingExperience,
                a.Form.Motivation,
                a.Form.QualificationSummary,
                a.Status.ToString(),
                a.Rev,
                a.DecisionReason,
                a.Status == TeacherApplicationStatus.Approved
                    && !db.Set<TeacherDecisionReceipt>()
                        .Any(receipt => receipt.ApplicationId == a.Id)
                    && !db.Set<TeacherAccountLink>()
                        .Any(link => link.LearnerId == a.ApplicantLearnerId)
            ))
            .ToArrayAsync(ct);
    }

    public async Task<StudyActivity[]> ActivityAsync(
        DateTimeOffset since,
        CancellationToken ct
    )
    {
        var selfStudy = await StudyActivityQueries.SelfStudyActivityAsync(
            db,
            since,
            ct
        );
        var courseActivity = await StudyActivityQueries.CourseActivityAsync(
            db,
            since,
            null,
            ct
        );
        return [.. selfStudy, .. courseActivity];
    }

    public Task<string[]> CourseStatusesAsync(CancellationToken ct) =>
        AdminCourseRow
            .Query(db)
            .Select(course => course.Status)
            .ToArrayAsync(ct);

    public Task<bool> GovernanceInitializedAsync(CancellationToken ct) =>
        GovernanceBootstrapState.IsInitializedAsync(db, ct);

    public async Task<(
        int Enrollments,
        int SelfStudy,
        int Courses
    )> CountsAsync(CancellationToken ct) =>
        (
            await db.Enrollments.CountAsync(ct),
            await db.Set<SelfStudySessionRow>().CountAsync(ct),
            await db.Sessions.CountAsync(ct)
        );
}
