namespace EStudy.Application.Identity.Access;

public sealed class TeacherCredentialAccess(IIdentityAccountFacts accounts)
{
    public async Task<bool> IsEligibleAsync(
        IdentityCredentialSnapshot credentials,
        AccountEligibilityState state,
        CancellationToken ct
    ) =>
        TeacherCredentialPolicy.HasEligibleCredentials(
            state,
            credentials.HasPassword,
            credentials.SecurityStamp
        )
        && await accounts.HasTeacherLinkAsync(credentials.Id, ct)
        && TeacherCredentialPolicy.AllowsGrants(
            await accounts.ReadGrantsAsync(credentials.Id, ct)
        );
}
