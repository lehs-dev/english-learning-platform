using EStudy.Application.Common;
using EStudy.Application.SelfStudy;

namespace EStudy.Application.Identity.TeacherPartnership;

public sealed class TeacherActivationService(
    ITeacherPartnershipAccounts accounts,
    ITeacherPartnershipIdentity credentials,
    ITeacherActivationGrants grants,
    ITeacherApplicationDecisions applications,
    ITeacherPartnershipUnitOfWork unitOfWork,
    TeacherPartnershipAccessService access,
    AccountGovernanceAuthority authority,
    TimeProvider clock
)
{
    public async Task<TeacherActivationView> ActivateAsync(
        TeacherActivationInput input,
        string password,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var ticket = await access.RequireLearnerAsync(ct);
        TeacherPartnershipErrors.ExpectAccount(
            ticket.UserId,
            input.ExpectedAccountId
        );
        await unitOfWork.AcquireApplicationAsync(ticket.UserId, ct);
        var link = await accounts.FindLearnerLinkAsync(ticket.UserId, ct)
            ?? throw TeacherPartnershipErrors.Missing();
        var grant = await grants.FindForLearnerAsync(
            input.GrantId,
            ticket.UserId,
            link.TeacherId,
            ct
        ) ?? throw TeacherPartnershipErrors.Missing();
        var teacher = await credentials.LoadCredentialsAsync(link.TeacherId, ct)
            ?? throw new InvalidOperationException(
                "Linked Teacher identity is missing."
            );
        var state = await accounts.LoadForUpdateAsync(link.TeacherId, ct)
            ?? throw new InvalidOperationException(
                "Linked Teacher state is missing."
            );
        if (state.IsSuspended)
            throw TeacherPartnershipErrors.Conflict();
        if (
            !await credentials.VerifyPasswordAsync(
                ticket.UserId,
                input.LearnerPassword!,
                ct
            )
        )
        {
            if (!await credentials.RecordFailedPasswordAsync(ticket.UserId, ct))
                throw TeacherPartnershipErrors.Conflict();
            // Identity persists its failed-attempt update inside this transaction.
            await transaction.CommitAsync(ct);
            throw new UseCaseException(
                403,
                "identity.reauthentication_failed",
                "Current Learner password is required."
            );
        }
        if (grant.ConsumedAt.HasValue)
        {
            TeacherActivationPolicy.RequireReplay(
                grant,
                input.RequestId,
                state,
                teacher
            );
            if (
                !await credentials.VerifyPasswordAsync(teacher.Id, password, ct)
            )
                throw TeacherPartnershipErrors.Conflict();
            await transaction.CommitAsync(ct);
            return new(teacher.Id, teacher.UserName!, state.ActivationState);
        }
        var now = clock.GetUtcNow();
        TeacherActivationPolicy.RequirePending(grant, state, teacher, now);
        if (await grants.RequestConsumedAsync(input.RequestId, ct))
            throw TeacherPartnershipErrors.Conflict();
        if (!await credentials.AddPasswordAsync(teacher.Id, password, ct))
            throw new UseCaseException(
                400,
                "identity.invalid_password",
                "Password does not meet the requirements."
            );
        var revision = await accounts.ActivateAsync(teacher.Id, now, ct);
        await grants.ConsumeAsync(grant.Id, input.RequestId, now, ct);
        await unitOfWork.AdvanceAuthorizationAsync(teacher.Id, ct);
        var applicationId = await applications.ApplicationForTeacherAsync(
            teacher.Id,
            ct
        );
        unitOfWork.AddNotice(ticket.UserId, applicationId, "Activated", now);
        unitOfWork.AddAudit(
            new(
                ticket.UserId,
                "teachers.activation.consume",
                "Account",
                teacher.Id,
                now,
                input.RequestId,
                new Dictionary<string, object?>
                {
                    ["grantId"] = grant.Id,
                    ["revision"] = revision,
                }
            )
        );
        await unitOfWork.SaveAsync(ct);
        await transaction.CommitAsync(ct);
        return new(teacher.Id, teacher.UserName!, "Active");
    }

    public async Task<TeacherGrantView> ReissueAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            Permissions.TeacherActivationReissue,
            false,
            true,
            ct
        );
        TeacherPartnershipErrors.ExpectAccount(
            actor.UserId,
            input.ExpectedAccountId
        );
        if (
            !actor.Scopes.Contains(UserManagementScope.AllTeachers)
            || !actor.Scopes.Contains(UserManagementScope.AllLearners)
        )
            throw TeacherPartnershipErrors.Missing();
        var result = await ReissueUnderLockAsync(
            actor.UserId,
            teacherId,
            input,
            false,
            ct
        );
        await transaction.CommitAsync(ct);
        return result;
    }

    public async Task ReissuePortalAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    )
    {
        var reason = input.Reason?.Trim();
        if (
            input.RequestId == Guid.Empty
            || input.ExpectedRevision == Guid.Empty
            || reason is not { Length: >= 1 and <= 1000 }
        )
            throw SelfStudyErrors.Invalid(
                "Cần phiên bản tài khoản và lý do dài từ 1 đến 1.000 ký tự."
            );
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await access.RequirePortalReissueActorAsync(
            input.ExpectedAccountId,
            ct
        );
        await ReissueUnderLockAsync(
            actor.Id,
            teacherId,
            input with
            {
                Reason = reason,
            },
            true,
            ct
        );
        await transaction.CommitAsync(ct);
    }

    private async Task<TeacherGrantView> ReissueUnderLockAsync(
        Guid actorId,
        Guid teacherId,
        TeacherReissueInput input,
        bool allowReplay,
        CancellationToken ct
    )
    {
        var link = await accounts.FindTeacherLinkAsync(teacherId, ct)
            ?? throw TeacherPartnershipErrors.Missing();
        await unitOfWork.AcquireApplicationAsync(link.LearnerId, ct);
        await access.RequireReviewTargetAsync(actorId, link.LearnerId, ct);
        var recorded = await grants.FindAsync(input.RequestId, ct);
        if (recorded is not null)
        {
            TeacherActivationPolicy.RequireReissueReplay(
                recorded,
                teacherId,
                actorId,
                input.Reason,
                allowReplay
            );
            return new(recorded.Id, recorded.ExpiresAt);
        }
        var state = await accounts.LoadForUpdateAsync(teacherId, ct)
            ?? throw new InvalidOperationException(
                "Linked Teacher state is missing."
            );
        TeacherActivationPolicy.RequireReissueState(
            state,
            input.ExpectedRevision
        );
        if (await credentials.HasPasswordAsync(teacherId, ct))
            throw TeacherPartnershipErrors.Conflict();
        var now = clock.GetUtcNow();
        var previous = await grants.CurrentForTeacherAsync(teacherId, ct);
        if (previous is not null)
            await grants.RevokeAsync(previous.Id, now, ct);
        var revision = await accounts.RenewActivationAsync(teacherId, now, ct);
        // Close the old filtered-unique grant before inserting its replacement.
        await unitOfWork.SaveAsync(ct);
        var next = TeacherActivationGrantSnapshot.Create(
            input.RequestId,
            link.LearnerId,
            teacherId,
            actorId,
            now,
            input.Reason
        );
        grants.Add(next);
        await unitOfWork.AdvanceAuthorizationAsync(teacherId, ct);
        unitOfWork.AddNotice(
            link.LearnerId,
            await applications.ApplicationForTeacherAsync(teacherId, ct),
            "Reissued",
            now
        );
        unitOfWork.AddAudit(
            new(
                actorId,
                "teachers.activation.reissue",
                "Account",
                teacherId,
                now,
                input.RequestId,
                new Dictionary<string, object?>
                {
                    ["revision"] = revision,
                    ["reason"] = input.Reason,
                    ["previousExpiresAt"] = previous?.ExpiresAt,
                    ["expiresAt"] = next.ExpiresAt,
                }
            )
        );
        await unitOfWork.SaveAsync(ct);
        return new(next.Id, next.ExpiresAt);
    }
}
