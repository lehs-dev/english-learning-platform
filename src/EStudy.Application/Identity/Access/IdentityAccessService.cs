namespace EStudy.Application.Identity.Access;

public sealed class IdentityAccessService(
    IIdentitySessionCredentials credentials,
    IIdentityAccountFacts accounts,
    TeacherCredentialAccess teachers
) : IIdentityAccess
{
    public async Task<bool> LoginAsync(
        string email,
        string password,
        bool rememberMe,
        CancellationToken ct
    )
    {
        ct.ThrowIfCancellationRequested();
        var user = await credentials.LoadByEmailAsync(email, ct);
        if (user is null || !user.EmailConfirmed)
            return false;
        var state = await accounts.LoadStateAsync(user.Id, ct);
        if (!AccountEligibilityPolicy.AllowsEmailSignIn(state))
            return false;
        return await credentials.PasswordSignInAsync(
            user.Id,
            password,
            rememberMe,
            ct
        );
    }

    public Task LogoutAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return credentials.SignOutAsync(ct);
    }

    public async Task<Actor?> GetActorAsync(Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var user = await credentials.ReadAsync(userId, ct);
        if (user is null || await credentials.IsLockedOutAsync(user.Id, ct))
            return null;
        var state = await accounts.ReadStateAsync(userId, ct);
        if (state?.AccountKind == "Teacher")
        {
            if (!await teachers.IsEligibleAsync(user, state, ct))
                return null;
        }
        else if (!AccountEligibilityPolicy.AllowsCurrentActor(user, state))
            return null;
        return new(
            userId,
            await accounts.ReadGrantsAsync(userId, ct),
            state?.AccountKind ?? "Learner"
        );
    }
}
