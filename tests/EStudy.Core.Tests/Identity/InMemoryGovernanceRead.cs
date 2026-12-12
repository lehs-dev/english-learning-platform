using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Application.Identity.AccountAdministration.Queries;
using EStudy.Core.Tests.Shared;

namespace EStudy.Core.Tests.Identity;

internal sealed class InMemoryGovernanceRead
    : IAuthorizationContext,
        IGovernanceRoleReader,
        IGovernanceAccountReader,
        IGovernanceAuditReader
{
    internal InMemoryGovernanceMutations Authority { get; }
    internal AccountGovernanceQueryService Service { get; }
    internal List<GovernanceRoleReadItem> Roles { get; } = [];
    internal GovernanceAccountView? Account { get; set; }
    internal List<GovernanceAuditView> Audit { get; } = [];
    internal AccountGovernanceReadScope? LastScope { get; private set; }
    internal Guid? LastActor { get; private set; }
    internal int LastOffset { get; private set; }
    internal int LastSize { get; private set; }
    internal bool HasMore { get; set; }
    internal bool FailRead { get; set; }
    internal int Reads { get; private set; }
    public bool IsDevelopment => true;

    internal InMemoryGovernanceRead(Guid actorId, DateTimeOffset now)
    {
        Authority = new(actorId, now);
        Service = new(
            this,
            new(Authority, Authority, new TestClock(now)),
            this,
            this,
            this
        );
    }

    public Task<IApplicationTransaction> BeginAsync(CancellationToken ct) =>
        Authority.BeginAsync(ct);

    public Task<bool> IsGovernanceInitializedAsync(CancellationToken ct) =>
        throw new NotSupportedException();

    Task<
        GovernanceReadResult<GovernanceRoleReadItem>
    > IGovernanceRoleReader.ReadAsync(
        Guid actorId,
        int offset,
        int size,
        CancellationToken ct
    )
    {
        BeforeRead(null, offset, size);
        LastActor = actorId;
        return Task.FromResult(
            new GovernanceReadResult<GovernanceRoleReadItem>(
                Roles.ToArray(),
                HasMore
            )
        );
    }

    public Task<GovernanceAccountView?> FindAsync(
        Guid userId,
        AccountGovernanceReadScope scope,
        CancellationToken ct
    )
    {
        BeforeRead(scope, 0, 1);
        return Task.FromResult(Account?.Id == userId ? Account : null);
    }

    Task<
        GovernanceReadResult<GovernanceAccountView>
    > IGovernanceAccountReader.ReadAsync(
        AccountGovernanceReadScope scope,
        int offset,
        int size,
        CancellationToken ct
    )
    {
        BeforeRead(scope, offset, size);
        return Task.FromResult(
            new GovernanceReadResult<GovernanceAccountView>(
                Account is null ? [] : [Account],
                HasMore
            )
        );
    }

    Task<
        GovernanceReadResult<GovernanceAuditView>
    > IGovernanceAuditReader.ReadAsync(
        AccountGovernanceReadScope scope,
        int offset,
        int size,
        CancellationToken ct
    )
    {
        BeforeRead(scope, offset, size);
        return Task.FromResult(
            new GovernanceReadResult<GovernanceAuditView>(
                Audit.ToArray(),
                HasMore
            )
        );
    }

    internal CurrentGovernanceActor Actor(bool structural = true) =>
        new(
            Authority.AuthorityAccount.UserId,
            Authority.ActorGrants,
            Authority.AuthorityAccount.Scopes,
            structural,
            Authority.Proof
        );

    private void BeforeRead(
        AccountGovernanceReadScope? scope,
        int offset,
        int size
    )
    {
        Authority.RequireTransaction();
        LastScope = scope;
        LastOffset = offset;
        LastSize = size;
        Reads++;
        if (FailRead)
            throw new InvalidOperationException("Query failed.");
    }
}
