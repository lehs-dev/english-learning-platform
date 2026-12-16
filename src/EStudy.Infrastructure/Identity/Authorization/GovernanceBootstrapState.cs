using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Identity;

internal static class GovernanceBootstrapState
{
    internal const string InitialAction = "identity.bootstrap.initial";

    internal static Task<bool> IsInitializedAsync(
        StudyDbContext database,
        CancellationToken cancellationToken
    ) =>
        database
            .Set<GovernanceAuditLog>()
            .AnyAsync(
                entry => entry.Action == InitialAction,
                cancellationToken
            );
}
