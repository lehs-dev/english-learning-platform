using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Application.Content;

public sealed class TeacherCourseScopeService(
    ITeacherCourseScopeStore store,
    ITeacherCourseScopeIdentity scopeIdentity,
    ITeacherCourseScopeUnitOfWork unitOfWork,
    AccountGovernanceAuthority authority,
    IIdentityAccess identity,
    TimeProvider clock
)
{
    public async Task<TeacherCourseScopeView?> ReadAsync(
        Guid teacherId,
        Guid versionId,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await RequireAdministratorAsync(false, ct);
        var target = await RequireTargetAsync(
            actor,
            teacherId,
            versionId,
            false,
            ct
        );
        var scope = await store.ReadAsync(teacherId, target.CourseId, ct);
        await transaction.CommitAsync(ct);
        return scope;
    }

    public async Task<IReadOnlyList<TeacherCourseChoice>> GuidanceCoursesAsync(
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var ticket = await scopeIdentity.ReadSessionAsync(ct)
            ?? throw AccountGovernanceAuthority.Denied();
        var actor = await identity.GetActorAsync(ticket.UserId, ct)
            ?? throw AccountGovernanceAuthority.Denied();
        if (
            ticket.ExpiresAt <= clock.GetUtcNow()
            || actor.AccountKind != "Teacher"
            || actor.Has(Permissions.AdminAccess)
            || !await scopeIdentity.HasCurrentSecurityStampAsync(
                actor.Id,
                ticket.Stamp,
                ct
            )
            || !await scopeIdentity.IsEligibleTeacherAsync(
                actor.Id,
                Permissions.ManageOwnTeacherOffering,
                ct
            )
        )
            throw AccountGovernanceAuthority.Denied();
        var courses = await store.ReadGuidanceCoursesAsync(actor.Id, ct);
        await transaction.CommitAsync(ct);
        return courses;
    }

    public Task<TeacherCourseScopeView> ChangeAsync(
        TeacherCourseScopeInput input,
        CancellationToken ct
    )
    {
        if (
            input.ExpectedAccountId == Guid.Empty
            || input.TeacherId == Guid.Empty
            || input.AnchorVersionId == Guid.Empty
            || input.ExpectedRevision == Guid.Empty
            || input.Reason?.Trim().Length is not (>= 1 and <= 500)
            || input.ExpectedRevision is null
                && !(input.Authoring || input.Guidance || input.Analytics)
        )
            throw new UseCaseException(
                400,
                "teachers.invalid_assignment",
                "Valid identifiers, revision and reason required."
            );
        return ChangeCoreAsync(
            input with
            {
                Reason = input.Reason!.Trim(),
            },
            ct
        );
    }

    private async Task<TeacherCourseScopeView> ChangeCoreAsync(
        TeacherCourseScopeInput input,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await RequireAdministratorAsync(true, ct);
        if (actor.UserId != input.ExpectedAccountId)
            throw new UseCaseException(
                409,
                "identity.account_changed",
                "Refresh current account."
            );

        var target = await RequireTargetAsync(
            actor,
            input.TeacherId,
            input.AnchorVersionId,
            input.Authoring || input.Guidance || input.Analytics,
            ct
        );
        await unitOfWork.AcquireExclusivePublicationAsync(target.CourseId, ct);
        var scope = await store.LoadAsync(input.TeacherId, target.CourseId, ct);
        if (scope?.Revision != input.ExpectedRevision)
            throw Conflict();
        if (
            scope is not null
            && scope.Authoring == input.Authoring
            && scope.Guidance == input.Guidance
            && scope.Analytics == input.Analytics
        )
        {
            await transaction.CommitAsync(ct);
            return View(scope);
        }

        var previous = scope is null ? null : View(scope);
        var now = clock.GetUtcNow();
        var revision = Guid.NewGuid();
        try
        {
            if (scope is null)
            {
                scope = new(
                    input.TeacherId,
                    target.CourseId,
                    target.VersionId,
                    actor.UserId,
                    revision,
                    input.Authoring,
                    input.Guidance,
                    input.Analytics,
                    now
                );
                store.Add(scope);
            }
            else
                scope.Change(
                    input.ExpectedRevision!.Value,
                    revision,
                    actor.UserId,
                    input.Authoring,
                    input.Guidance,
                    input.Analytics,
                    now
                );

            // Revocation closes an offering; a later grant never reopens it.
            // Advancing the authorization epoch also terminates existing consent.
            if (previous?.Guidance == true && !input.Guidance)
                await CloseOfferingAsync(scope, actor.UserId, now, ct);

            await unitOfWork.AdvanceAuthorizationEpochAsync(
                input.TeacherId,
                ct
            );
            unitOfWork.AddAudit(
                new(
                    actor.UserId,
                    "teachers.course_scope.change",
                    "Course",
                    scope.CourseId,
                    now,
                    revision,
                    new
                    {
                        teacherId = scope.TeacherId,
                        previous,
                        revision,
                        input.Authoring,
                        input.Guidance,
                        input.Analytics,
                        input.Reason,
                    }
                )
            );
            if (!await unitOfWork.TrySaveAsync(ct))
                throw Conflict();
        }
        catch (DomainException error)
        {
            throw new UseCaseException(409, error.Code, error.Message);
        }

        await transaction.CommitAsync(ct);
        return View(scope);
    }

    private async Task CloseOfferingAsync(
        TeacherCourseScope scope,
        Guid actorId,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var offering = await store.LoadOfferingAsync(
            scope.TeacherId,
            scope.CourseId,
            ct
        );
        if (offering?.IsOpen != true)
            return;
        var old = offering.Revision;
        offering.Change(old, Guid.NewGuid(), offering.Capacity, false);
        unitOfWork.AddAudit(
            new(
                actorId,
                "teachers.offering.scope_revoke",
                "TeacherOffering",
                offering.Id,
                now,
                offering.Revision,
                new { old, courseId = scope.CourseId }
            )
        );
    }

    private async Task<CurrentGovernanceActor> RequireAdministratorAsync(
        bool write,
        CancellationToken ct
    )
    {
        // Course assignment requires structural Super Admin, the explicit
        // assignment permission, and AllTeachers scope together.
        var actor = await authority.RequireAsync(
            Permissions.AssignTeachers,
            true,
            write,
            ct
        );
        if (!actor.Scopes.Contains(UserManagementScope.AllTeachers))
            throw AccountGovernanceAuthority.Denied();
        return actor;
    }

    private async Task<TeacherCourseScopeTarget> RequireTargetAsync(
        CurrentGovernanceActor actor,
        Guid teacherId,
        Guid versionId,
        bool requireActive,
        CancellationToken ct
    )
    {
        if (
            teacherId == actor.UserId
            || await scopeIdentity.IsLinkedTeacherAsync(
                actor.UserId,
                teacherId,
                ct
            )
            || !await scopeIdentity.HasTeacherAccountLinkAsync(teacherId, ct)
            || (
                await scopeIdentity.ReadPermissionsAsync(teacherId, ct)
            ).Contains(Permissions.AdminAccess)
        )
            throw Missing();
        if (
            requireActive
            && !await scopeIdentity.IsEligibleTeacherAsync(
                teacherId,
                Permissions.ManageOwnTeacherProfile,
                ct
            )
        )
            throw Missing();

        var target = await store.FindTargetAsync(versionId, ct)
            ?? throw Missing();
        if (
            target.AuthorId == teacherId
            || await store.HasConflictingProvenanceAsync(
                target.CourseId,
                target.AuthorId,
                ct
            )
        )
            throw Missing();
        return target;
    }

    private static TeacherCourseScopeView View(TeacherCourseScope scope) =>
        new(
            scope.TeacherId,
            scope.CourseId,
            scope.AnchorVersionId,
            scope.Revision,
            scope.Authoring,
            scope.Guidance,
            scope.Analytics,
            scope.ChangedAt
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
