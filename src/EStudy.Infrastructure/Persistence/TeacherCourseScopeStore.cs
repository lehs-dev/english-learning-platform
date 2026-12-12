using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class TeacherCourseScopeStore(
    StudyDbContext db,
    GovernanceAuthority authority,
    MfaSessionContext session,
    IIdentityAccess identity,
    CoursePublicationStore publications,
    TimeProvider clock
) : ITeacherCourseScopes
{
    // Explicit global assignment authority is restricted to structural Super
    // Admin with AllTeachers AND activated teachers.assign. No implicit grant
    // from either owner status or the report scope.
    private async Task<CurrentGovernanceActor> AdminAsync(
        bool write,
        CancellationToken ct
    )
    {
        var actor = await authority.RequireAsync(
            Permissions.AssignTeachers,
            true,
            write,
            ct
        );
        if (!actor.Scopes.Contains(UserManagementScope.AllTeachers))
            throw GovernanceAuthority.Denied();
        return actor;
    }

    private async Task<CourseVersion> TargetAsync(
        CurrentGovernanceActor actor,
        Guid teacher,
        Guid versionId,
        bool requireActive,
        CancellationToken ct
    )
    {
        if (
            teacher == actor.UserId
            || await db.Set<TeacherAccountLink>()
                .AnyAsync(
                    l => l.LearnerId == actor.UserId && l.TeacherId == teacher,
                    ct
                )
            || !await db.Set<TeacherAccountLink>()
                .AnyAsync(l => l.TeacherId == teacher, ct)
            || (
                await CurrentIdentityGrants.ReadGovernanceAsync(db, teacher, ct)
            ).Contains(Permissions.AdminAccess)
        )
            throw Missing();
        if (
            requireActive
            && !await TeacherAccessQuery
                .EligibleTeachers(db, Permissions.ManageOwnTeacherProfile)
                .ContainsAsync(teacher, ct)
        )
            throw Missing();
        var version = await db
            .CourseVersions.AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == versionId, ct)
            ?? throw Missing();
        if (
            version.AuthorId == teacher
            || await db.CourseVersions.AnyAsync(
                v =>
                    v.CourseId == version.CourseId
                    && (
                        v.AuthorId != version.AuthorId
                        || !v.ContributorProvenanceComplete
                    ),
                ct
            )
        )
            throw Missing();
        return version;
    }

    public async Task<TeacherCourseScopeView?> ReadAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await AdminAsync(false, ct);
        var version = await TargetAsync(actor, teacherId, versionId, false, ct);
        var row = await db.Set<TeacherCourseScope>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                s => s.TeacherId == teacherId && s.CourseId == version.CourseId,
                ct
            );
        await tx.CommitAsync(ct);
        return row is null ? null : View(row);
    }

    public async Task<TeacherCourseScopeView> ChangeAsync(
        TeacherCourseScopeInput input,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var actor = await AdminAsync(true, ct);
        if (actor.UserId != input.ExpectedAccountId)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh current account."
            );
        var version = await TargetAsync(
            actor,
            input.TeacherId,
            input.AnchorVersionId,
            input.Authoring || input.Guidance || input.Analytics,
            ct
        );
        await publications.AcquireAsync(
            version.CourseId,
            PublicationLock.Exclusive,
            ct
        );
        var scopes = db.Set<TeacherCourseScope>();
        var row = await scopes.SingleOrDefaultAsync(
            s =>
                s.TeacherId == input.TeacherId
                && s.CourseId == version.CourseId,
            ct
        );
        if (row?.Revision != input.ExpectedRevision)
            throw Conflict();
        if (
            row is not null
            && row.Authoring == input.Authoring
            && row.Guidance == input.Guidance
            && row.Analytics == input.Analytics
        )
        {
            await tx.CommitAsync(ct);
            return View(row);
        }
        var previous = row is null ? null : View(row);
        var now = clock.GetUtcNow();
        var next = Guid.NewGuid();
        try
        {
            if (row is null)
            {
                row = new(
                    input.TeacherId,
                    version.CourseId,
                    version.Id,
                    actor.UserId,
                    next,
                    input.Authoring,
                    input.Guidance,
                    input.Analytics,
                    now
                );
                scopes.Add(row);
            }
            else
                row.Change(
                    input.ExpectedRevision!.Value,
                    next,
                    actor.UserId,
                    input.Authoring,
                    input.Guidance,
                    input.Analytics,
                    now
                );
            // Revoke explicitly closes any offering; regrant cannot silently
            // reopen it. Epoch writer also terminates consent, preserving facts.
            if (previous?.Guidance == true && !input.Guidance)
            {
                var offering = await db.Set<TeacherOffering>()
                    .SingleOrDefaultAsync(
                        o =>
                            o.TeacherId == row.TeacherId
                            && o.CourseId == row.CourseId,
                        ct
                    );
                if (offering?.IsOpen == true)
                {
                    var old = offering.Revision;
                    offering.Change(
                        old,
                        Guid.NewGuid(),
                        offering.Capacity,
                        false
                    );
                    db.Set<GovernanceAuditLog>()
                        .Add(
                            new(
                                actor.UserId,
                                "teachers.offering.scope_revoke",
                                "TeacherOffering",
                                offering.Id,
                                now,
                                offering.Revision,
                                new { old, courseId = row.CourseId }
                            )
                        );
                }
            }
            await AuthorizationEpochs.AdvanceAsync(db, [input.TeacherId], ct);
            db.Set<GovernanceAuditLog>()
                .Add(
                    new(
                        actor.UserId,
                        "teachers.course_scope.change",
                        "Course",
                        row.CourseId,
                        now,
                        next,
                        new
                        {
                            teacherId = row.TeacherId,
                            previous,
                            revision = next,
                            input.Authoring,
                            input.Guidance,
                            input.Analytics,
                            input.Reason,
                        }
                    )
                );
            await db.SaveChangesAsync(ct);
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(409, ex.Code, ex.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict();
        }
        await tx.CommitAsync(ct);
        return View(row);
    }

    public async Task<IReadOnlyList<TeacherCourseChoice>> GuidanceCoursesAsync(
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        var ticket = await session.ReadAsync()
            ?? throw GovernanceAuthority.Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw GovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || actor.AccountKind != "Teacher"
            || actor.Has(Permissions.AdminAccess)
            || !await db.Users.AnyAsync(
                u => u.Id == actor.Id && u.SecurityStamp == ticket.Stamp,
                ct
            )
            || !await TeacherAccessQuery
                .EligibleTeachers(db, Permissions.ManageOwnTeacherOffering)
                .ContainsAsync(actor.Id, ct)
        )
            throw GovernanceAuthority.Denied();
        var rows = await db
            .CourseVersions.AsNoTracking()
            .Where(v =>
                (
                    v.AuthorId == actor.Id
                    || db.Set<TeacherCourseScope>()
                        .Any(s =>
                            s.TeacherId == actor.Id
                            && s.CourseId == v.CourseId
                            && s.Guidance
                        )
                )
                && !db.CourseVersions.Any(other =>
                    other.CourseId == v.CourseId && other.AuthorId != v.AuthorId
                )
                && !db.CourseVersions.Any(other =>
                    other.CourseId == v.CourseId && other.Number > v.Number
                )
            )
            .OrderBy(v => v.Title)
            .ThenBy(v => v.CourseId)
            .Take(100)
            .Select(v => new TeacherCourseChoice(v.CourseId, v.Title))
            .ToArrayAsync(ct);
        await tx.CommitAsync(ct);
        return rows;
    }

    private static TeacherCourseScopeView View(TeacherCourseScope x) =>
        new(
            x.TeacherId,
            x.CourseId,
            x.AnchorVersionId,
            x.Revision,
            x.Authoring,
            x.Guidance,
            x.Analytics,
            x.ChangedAt
        );

    private static UseCaseException Missing() =>
        new(
            404,
            "teachers.assignment_not_found",
            "Course assignment target unavailable."
        );

    private static UseCaseException Conflict() =>
        new(409, "teachers.assignment_conflict", "Refresh course assignment.");
}
