namespace EStudy.Application.Identity;

public sealed class GovernedAdminReadService(
    IAuthorizationContext context,
    AccountGovernanceAuthority authority
) : IGovernedAdminRead
{
    public async Task<T> ExecuteAsync<T>(
        string permission,
        bool allLearners,
        Func<Task<T>> operation,
        CancellationToken ct
    )
    {
        await using var transaction = await context.BeginAsync(ct);
        if (
            !context.IsDevelopment
            || await context.IsGovernanceInitializedAsync(ct)
        )
        {
            var actor = await authority.RequireAsync(
                permission,
                false,
                false,
                ct
            );
            if (
                allLearners
                && !actor.Scopes.Contains(UserManagementScope.AllLearners)
            )
                throw AccountGovernanceAuthority.Denied();
        }
        var result = await operation();
        await transaction.CommitAsync(ct);
        return result;
    }
}
