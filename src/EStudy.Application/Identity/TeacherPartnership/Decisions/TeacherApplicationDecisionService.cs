using EStudy.Application.Common;
using EStudy.Domain.Common;
using TeacherApplicationAggregate = EStudy.Domain.Identity.TeacherApplication;

namespace EStudy.Application.Identity.TeacherPartnership;

public sealed class TeacherApplicationDecisionService(
    ITeacherApplicationDecisions applications,
    ITeacherPartnershipAccounts accounts,
    ITeacherActivationGrants grants,
    ITeacherPartnershipUnitOfWork unitOfWork,
    TeacherPartnershipAccessService access,
    TeacherPartnershipRoleService roles,
    AccountGovernanceAuthority authority,
    TimeProvider clock
)
{
    public async Task<TeacherDecisionReceiptView> DecideAsync(
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await authority.RequireAsync(
            approve
                ? Permissions.TeacherApplicationApprove
                : Permissions.TeacherApplicationReview,
            false,
            true,
            ct
        );
        TeacherPartnershipErrors.ExpectAccount(
            actor.UserId,
            input.ExpectedAccountId
        );
        if (!actor.Scopes.Contains(UserManagementScope.AllLearners))
            throw TeacherPartnershipErrors.Missing();
        var receipt = await DecideUnderLockAsync(
            actor.UserId,
            applicationId,
            input,
            approve,
            false,
            ct
        );
        await transaction.CommitAsync(ct);
        return receipt;
    }

    public async Task DecidePortalAsync(
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    )
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var actor = await access.RequirePortalDecisionActorAsync(
            input.ExpectedAccountId,
            ct
        );
        try
        {
            await DecideUnderLockAsync(
                actor.Id,
                applicationId,
                input,
                approve,
                true,
                ct
            );
            await transaction.CommitAsync(ct);
        }
        catch (UseCaseException error) when (error.Status == 409)
        {
            throw new UseCaseException(
                409,
                error.Code,
                "Hồ sơ hoặc tài khoản đã thay đổi. Hãy tải lại và thử lại."
            );
        }
    }

    private async Task<TeacherDecisionReceiptView> DecideUnderLockAsync(
        Guid actorId,
        Guid applicationId,
        TeacherDecisionInput input,
        bool approve,
        bool recoverLegacyApproval,
        CancellationToken ct
    )
    {
        var learnerId = await applications.ApplicantAsync(applicationId, ct)
            ?? throw TeacherPartnershipErrors.Missing();
        await unitOfWork.AcquireApplicationAsync(learnerId, ct);
        await access.RequireReviewTargetAsync(actorId, learnerId, ct);
        var application = await applications.LoadAsync(applicationId, ct);
        var existing = await applications.ReceiptAsync(applicationId, ct);
        if (existing is not null)
        {
            TeacherDecisionPolicy.RequireReplay(
                existing,
                application,
                actorId,
                input,
                approve
            );
            return Receipt(application, existing.TeacherId);
        }
        if (await applications.RequestExistsAsync(input.RequestId, ct))
            throw TeacherPartnershipErrors.Conflict();
        var legacyApproval = TeacherDecisionPolicy.IsLegacyApproval(
            application,
            approve,
            recoverLegacyApproval
        );
        TeacherDecisionPolicy.RequireDecision(
            application,
            input.ExpectedRevision,
            legacyApproval
        );
        if (await applications.HasSuccessorAsync(applicationId, ct))
            throw TeacherPartnershipErrors.Conflict();
        var now = clock.GetUtcNow();
        var revision = Guid.NewGuid();
        Guid? teacherId = null;
        try
        {
            if (approve)
            {
                if (
                    await accounts.FindLearnerLinkAsync(learnerId, ct)
                    is not null
                )
                    throw TeacherPartnershipErrors.Conflict();
                if (legacyApproval)
                    application.RecordProvisioning(
                        input.ExpectedRevision,
                        revision
                    );
                else
                    application.Approve(
                        actorId,
                        input.ExpectedRevision,
                        revision,
                        now
                    );
                var roleId = await roles.RequireAsync(actorId, ct);
                teacherId = Guid.NewGuid();
                accounts.AddPendingTeacher(
                    new(
                        teacherId.Value,
                        learnerId,
                        roleId,
                        "t_" + Guid.NewGuid().ToString("N"),
                        recoverLegacyApproval
                            ? TeacherDecisionPolicy.LegacyDisplayName(
                                application.Form.FullName
                            )
                            : null,
                        now
                    )
                );
                await unitOfWork.AdvanceAuthorizationAsync(teacherId.Value, ct);
                grants.Add(
                    TeacherActivationGrantSnapshot.Create(
                        Guid.NewGuid(),
                        learnerId,
                        teacherId.Value,
                        actorId,
                        now,
                        null
                    )
                );
            }
            else
                application.Reject(
                    actorId,
                    input.ExpectedRevision,
                    revision,
                    input.Reason,
                    now
                );
        }
        catch (DomainException error)
        {
            throw new UseCaseException(409, error.Code, error.Message);
        }
        applications.AddReceipt(
            new(
                applicationId,
                input.RequestId,
                input.ExpectedRevision,
                revision,
                actorId,
                teacherId
            )
        );
        unitOfWork.AddNotice(
            learnerId,
            applicationId,
            approve ? "Approved" : "Rejected",
            now
        );
        unitOfWork.AddAudit(
            new(
                actorId,
                legacyApproval ? "teachers.application.provision_approved"
                    : approve ? "teachers.application.approve"
                    : "teachers.application.reject",
                "TeacherApplication",
                applicationId,
                now,
                input.RequestId,
                new Dictionary<string, object?>
                {
                    ["expectedRevision"] = input.ExpectedRevision,
                    ["revision"] = revision,
                    ["teacherId"] = teacherId,
                    ["reason"] = input.Reason,
                }
            )
        );
        await unitOfWork.SaveAsync(ct);
        return Receipt(application, teacherId);
    }

    private static TeacherDecisionReceiptView Receipt(
        TeacherApplicationAggregate application,
        Guid? teacherId
    ) =>
        new(
            application.Id,
            application.Rev,
            application.Status.ToString(),
            teacherId
        );
}
