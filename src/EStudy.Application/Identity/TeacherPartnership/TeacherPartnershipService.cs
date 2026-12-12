using EStudy.Application.Common;
using EStudy.Application.Identity.TeacherPartnership;

namespace EStudy.Application.Identity;

public sealed class TeacherPartnershipService(
    TeacherApplicationDecisionService decisions,
    TeacherActivationService activation,
    TeacherPartnershipAccountService accounts
)
{
    public Task<TeacherDecisionReceiptView> DecideAsync(
        Guid id,
        TeacherDecisionInput input,
        bool approve,
        CancellationToken ct
    )
    {
        if (
            id == Guid.Empty
            || input.ExpectedRevision == Guid.Empty
            || input.RequestId == Guid.Empty
        )
            throw new UseCaseException(
                400,
                "teacher_application.invalid_request",
                "Application, revision and request ID required."
            );
        var reason = input.Reason?.Trim();
        if (
            approve
                ? !string.IsNullOrEmpty(reason)
                : reason is not { Length: >= 1 and <= 2000 }
        )
            throw new UseCaseException(
                400,
                "teacher_application.invalid_reason",
                "A rejection requires a reason of 1–2000 characters."
            );
        return decisions.DecideAsync(
            id,
            input with
            {
                Reason = approve ? null : reason,
            },
            approve,
            ct
        );
    }

    public Task<TeacherPartnershipView> ReadAsync(CancellationToken ct) =>
        accounts.ReadAsync(ct);

    public Task<TeacherActivationView> ActivateAsync(
        TeacherActivationInput input,
        CancellationToken ct
    )
    {
        if (
            input.GrantId == Guid.Empty
            || input.RequestId == Guid.Empty
            || input.LearnerPassword is not { Length: >= 8 and <= 128 }
        )
            throw new UseCaseException(
                400,
                "identity.invalid_activation",
                "Valid activation request and current Learner password required."
            );
        var password = IdentityInput.ValidatePassword(
            input.NewPassword,
            input.ConfirmPassword
        );
        return activation.ActivateAsync(input, password, ct);
    }

    public Task<TeacherGrantView> ReissueAsync(
        Guid teacherId,
        TeacherReissueInput input,
        CancellationToken ct
    )
    {
        if (
            teacherId == Guid.Empty
            || input.RequestId == Guid.Empty
            || input.ExpectedRevision == Guid.Empty
            || input.Reason?.Trim() is not { Length: >= 1 and <= 1000 }
        )
            throw new UseCaseException(
                400,
                "identity.invalid_activation",
                "Teacher, revision, request ID and reason required."
            );
        return activation.ReissueAsync(
            teacherId,
            input with
            {
                Reason = input.Reason.Trim(),
            },
            ct
        );
    }

    public Task<TeacherWorkspaceView> WorkspaceAsync(CancellationToken ct) =>
        accounts.WorkspaceAsync(ct);

    public Task<bool> LoginAsync(
        string? username,
        string? password,
        CancellationToken ct
    ) =>
        username is { Length: 34 }
        && username.StartsWith("t_", StringComparison.Ordinal)
        && username
            .Skip(2)
            .All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f')
        && password is { Length: >= 8 and <= 128 }
            ? accounts.LoginAsync(username, password, ct)
            : Task.FromResult(false);
}
