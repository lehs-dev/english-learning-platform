using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Identity;

internal sealed class SqlAuthorizationContext(
    StudyDbContext database,
    IHostEnvironment environment
) : IAuthorizationContext
{
    public bool IsDevelopment => environment.IsDevelopment();

    public async Task<IApplicationTransaction> BeginAsync(
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await GovernanceSecurityTransaction.BeginAsync(database, ct)
        );

    public Task<bool> IsGovernanceInitializedAsync(CancellationToken ct) =>
        GovernanceBootstrapState.IsInitializedAsync(database, ct);
}
