namespace EStudy.Application.Identity.TeacherPartnership;

public sealed class TeacherPartnershipAccountService(
    ITeacherPartnershipIdentity credentials,
    ITeacherPartnershipAccounts accounts,
    ITeacherActivationGrants grants,
    ITeacherPartnershipUnitOfWork unitOfWork,
    TeacherPartnershipAccessService access,
    TimeProvider clock
)
{
    public async Task<TeacherPartnershipView> ReadAsync(CancellationToken ct)
    {
        await using var transaction = await unitOfWork.BeginAsync(ct);
        var ticket = await access.RequireLearnerAsync(ct);
        var link = await accounts.FindLearnerLinkAsync(ticket.UserId, ct);
        TeacherActivationView? teacher = null;
        TeacherGrantView? grant = null;
        if (link is not null)
        {
            var state = await accounts.ReadAccessAsync(link.TeacherId, ct)
                ?? throw new InvalidOperationException(
                    "Linked Teacher state is missing."
                );
            var user = await credentials.ReadCredentialsAsync(
                link.TeacherId,
                ct
            )
                ?? throw new InvalidOperationException(
                    "Linked Teacher identity is missing."
                );
            teacher = new(
                link.TeacherId,
                user.UserName!,
                state.ActivationState
            );
            if (
                state.ActivationState == "PendingActivation"
                && !state.IsSuspended
            )
            {
                var now = clock.GetUtcNow();
                var current = await grants.CurrentForLearnerAsync(
                    ticket.UserId,
                    link.TeacherId,
                    ct
                );
                if (
                    current is not null
                    && TeacherActivationPolicy.Available(current, now)
                )
                    grant = new(current.Id, current.ExpiresAt);
            }
        }
        var notices = await accounts.NoticesAsync(ticket.UserId, ct);
        await transaction.CommitAsync(ct);
        return new(ticket.UserId, teacher, grant, notices);
    }

    public async Task<bool> LoginAsync(
        string userName,
        string password,
        CancellationToken ct
    )
    {
        var user = await credentials.LoadCredentialsByNameAsync(userName, ct);
        if (
            user is null
            || user.UserName != userName
            || !await access.IsActiveTeacherAsync(user.Id, ct)
        )
            return false;
        return await credentials.PasswordSignInAsync(user.Id, password, ct);
    }

    public async Task<TeacherWorkspaceView> WorkspaceAsync(CancellationToken ct)
    {
        var ticket = await credentials.ReadSessionAsync(ct)
            ?? throw TeacherPartnershipErrors.Denied();
        if (!await access.IsActiveTeacherAsync(ticket.UserId, ct))
            throw TeacherPartnershipErrors.Denied();
        var user = await credentials.ReadCredentialsAsync(ticket.UserId, ct)
            ?? throw new InvalidOperationException(
                "Current Teacher identity is missing."
            );
        if (
            user.SecurityStamp != ticket.Stamp
            || await credentials.IsLockedOutAsync(user.Id, ct)
        )
            throw TeacherPartnershipErrors.Denied();
        return new(
            user.Id,
            user.UserName!,
            await credentials.ReadGrantsAsync(user.Id, ct),
            user.EmailConfirmed
        );
    }
}
