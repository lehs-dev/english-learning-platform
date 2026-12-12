using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Identity;

internal sealed class GovernedAdminRead(
    StudyDbContext db,
    GovernanceAuthority authority,
    IHostEnvironment environment
) : IGovernedAdminRead
{
    public async Task<T> ExecuteAsync<T>(
        string permission,
        bool allLearners,
        Func<Task<T>> operation,
        CancellationToken ct
    )
    {
        await using var tx = await GovernanceSecurityTransaction.BeginAsync(
            db,
            ct
        );
        if (
            !environment.IsDevelopment()
            || await ControlledGovernanceBootstrap.IsInitializedAsync(db, ct)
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
                throw GovernanceAuthority.Denied();
        }
        var value = await operation();
        await tx.CommitAsync(ct);
        return value;
    }
}
