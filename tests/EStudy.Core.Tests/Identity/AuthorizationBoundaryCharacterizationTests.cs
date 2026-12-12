using EStudy.Application.Common;
using EStudy.Application.Content;
using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Identity;

internal static class AuthorizationBoundaryCharacterizationTests
{
    private static readonly DateTimeOffset Now = new(
        2026,
        12,
        12,
        9,
        0,
        0,
        TimeSpan.Zero
    );
    private static readonly Guid UserId = Guid.Parse(
        "88c19b5d-a7c2-493c-95d4-3e65516545b9"
    );

    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Authorization boundary characterization",
            (
                "Content mutation refuses non-development before opening a transaction",
                NonDevelopment
            ),
            (
                "Content mutation rejects mismatched cookie identity before database work",
                ChangedCookie
            ),
            (
                "Content mutation checks security stamp after the shared security lock",
                ChangedStamp
            ),
            (
                "Content mutation uses current grants rather than the supplied actor",
                CurrentGrants
            ),
            (
                "Editorial review maps to the governed return-content permission",
                EditorialPermission
            ),
            (
                "Author creation preserves its non-governed path after provisioning",
                AuthorCreation
            ),
            (
                "Uninitialized local admin read still commits its read transaction",
                LocalAdminRead
            ),
            (
                "Governed admin read enforces all-learner scope before invoking its operation",
                AllLearnerScope
            ),
            (
                "Failed privileged operation rolls back instead of committing",
                FailedOperation
            )
        );

    private static async Task NonDevelopment()
    {
        var context = new BoundaryContext { IsDevelopment = false };
        await UseCaseErrorAsync(403, "identity.privileged_mfa_required", () =>
            context
                .Content()
                .ExecuteAsync(
                    context.Actor,
                    Permissions.Create,
                    _ => Task.FromResult(1),
                    default
                )
        );
        Equal(0, context.Events.Count);
    }

    private static async Task ChangedCookie()
    {
        var context = new BoundaryContext
        {
            Session = new(Guid.NewGuid(), "stamp"),
        };
        await UseCaseErrorAsync(401, "identity.invalid_session", () =>
            context
                .Content()
                .ExecuteAsync(
                    context.Actor,
                    Permissions.Create,
                    _ => Task.FromResult(1),
                    default
                )
        );
        Equal("cookie", string.Join(",", context.Events));
    }

    private static async Task ChangedStamp()
    {
        var context = new BoundaryContext { CurrentStamp = "STAMP" };
        await UseCaseErrorAsync(401, "identity.invalid_session", () =>
            context
                .Content()
                .ExecuteAsync(
                    context.Actor,
                    Permissions.Create,
                    _ => Task.FromResult(1),
                    default
                )
        );
        Equal("cookie,begin,stamp,rollback", string.Join(",", context.Events));
    }

    private static async Task CurrentGrants()
    {
        var context = new BoundaryContext();
        var stale = context.Actor;
        context.Identity.Current = new(UserId, new HashSet<string>());
        await UseCaseErrorAsync(403, "access.denied", () =>
            context
                .Content()
                .ExecuteAsync(
                    stale,
                    Permissions.Create,
                    _ => Task.FromResult(1),
                    default
                )
        );
        Equal(false, context.Events.Contains("commit"));
    }

    private static async Task EditorialPermission()
    {
        var context = new BoundaryContext { Initialized = true };
        context.Grants.Remove(Permissions.Review);
        context.Grants.Add(Permissions.ReturnContent);
        var result = await context
            .Content()
            .ExecuteAsync(
                context.Actor,
                Permissions.Review,
                actor => Task.FromResult(actor.Id),
                default
            );
        Equal(UserId, result);
        Equal(
            true,
            context.Events.IndexOf("begin") < context.Events.IndexOf("proof")
        );
        Equal("commit", context.Events[^1]);
    }

    private static async Task AuthorCreation()
    {
        var context = new BoundaryContext
        {
            Initialized = true,
            ProofAvailable = false,
        };
        context.Identity.Current = new(
            UserId,
            new HashSet<string> { Permissions.Create }
        );
        var result = await context
            .Content()
            .ExecuteAsync(
                context.Actor,
                Permissions.Create,
                actor => Task.FromResult(actor.Has(Permissions.AdminAccess)),
                default
            );
        Equal(false, result);
        Equal(false, context.Events.Contains("initialized"));
        Equal(false, context.Events.Contains("proof"));
        Equal("commit", context.Events[^1]);
    }

    private static async Task LocalAdminRead()
    {
        var context = new BoundaryContext { ProofAvailable = false };
        var result = await context
            .Read()
            .ExecuteAsync(
                Permissions.ReadAudit,
                true,
                () => Task.FromResult(7),
                default
            );
        Equal(7, result);
        Equal("begin,initialized,commit", string.Join(",", context.Events));
    }

    private static async Task AllLearnerScope()
    {
        var context = new BoundaryContext { Initialized = true };
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context
                .Read()
                .ExecuteAsync<int>(
                    Permissions.ReadAudit,
                    true,
                    () =>
                        throw new InvalidOperationException(
                            "Operation must not run."
                        ),
                    default
                )
        );
        Equal("rollback", context.Events[^1]);
        context.Scopes.Add(UserManagementScope.AllLearners);
        Equal(
            9,
            await context
                .Read()
                .ExecuteAsync(
                    Permissions.ReadAudit,
                    true,
                    () => Task.FromResult(9),
                    default
                )
        );
    }

    private static async Task FailedOperation()
    {
        var context = new BoundaryContext();
        await ThrowsAsync<InvalidOperationException>(() =>
            context
                .Content()
                .ExecuteAsync<int>(
                    context.Actor,
                    Permissions.Create,
                    _ => throw new InvalidOperationException("Save failed."),
                    default
                )
        );
        Equal(false, context.Events.Contains("commit"));
        Equal("rollback", context.Events[^1]);
    }

    private sealed class BoundaryContext
        : IAuthorizationContext,
            IContentSessionIdentity,
            IGovernanceAuthorityStore,
            IGovernanceProofSource
    {
        internal readonly List<string> Events = [];
        internal readonly HashSet<string> Grants = new(
            AccountAuthorizationPolicy.ProtectedCapabilities,
            StringComparer.Ordinal
        );
        internal readonly HashSet<UserManagementScope> Scopes = [];
        internal readonly TestIdentity Identity = new(
            new(
                UserId,
                new HashSet<string>
                {
                    Permissions.Create,
                    Permissions.Review,
                    Permissions.AdminAccess,
                }
            )
        );
        internal Actor Actor => Identity.Current;
        internal ContentSessionIdentity? Session = new(UserId, "stamp");
        internal string? CurrentStamp = "stamp";
        internal bool Initialized;
        internal bool ProofAvailable = true;
        public bool IsDevelopment { get; set; } = true;

        internal PrivilegedContentTransactionService Content() =>
            new(this, this, Identity, Authority());

        internal GovernedAdminReadService Read() => new(this, Authority());

        private AccountGovernanceAuthority Authority() =>
            new(this, this, new TestClock(Now));

        public Task<IApplicationTransaction> BeginAsync(CancellationToken ct)
        {
            Events.Add("begin");
            return Task.FromResult<IApplicationTransaction>(
                new TestApplicationTransaction(
                    () => Events.Add("commit"),
                    () => Events.Add("rollback")
                )
            );
        }

        public Task<bool> IsGovernanceInitializedAsync(CancellationToken ct)
        {
            Events.Add("initialized");
            return Task.FromResult(Initialized);
        }

        public ContentSessionIdentity? ReadCurrent()
        {
            Events.Add("cookie");
            return Session;
        }

        public Task<string?> ReadSecurityStampAsync(
            Guid userId,
            CancellationToken ct
        )
        {
            Events.Add("stamp");
            return Task.FromResult(CurrentStamp);
        }

        public void RequireTransaction() =>
            Equal(true, Events.Contains("begin"));

        public Task<GovernanceSessionProof?> ReadCurrentAsync(
            CancellationToken ct
        )
        {
            Events.Add("proof");
            return Task.FromResult<GovernanceSessionProof?>(
                ProofAvailable
                    ? new(
                        UserId,
                        Guid.NewGuid(),
                        "stamp",
                        1,
                        Now.AddHours(-1),
                        Now.AddHours(1),
                        Now
                    )
                    : null
            );
        }

        public Task<GovernanceAuthorityAccount?> FindAccountAsync(
            Guid userId,
            CancellationToken ct
        ) =>
            Task.FromResult<GovernanceAuthorityAccount?>(
                new(
                    UserId,
                    true,
                    "stamp",
                    true,
                    "Admin",
                    "Active",
                    Now.AddDays(-1),
                    false,
                    false,
                    null,
                    1,
                    Scopes
                )
            );

        public Task<IReadOnlySet<string>> ReadGrantsAsync(
            Guid userId,
            CancellationToken ct
        ) => Task.FromResult<IReadOnlySet<string>>(Grants);

        public Task<
            IReadOnlyList<GovernanceAuthorityAccount>
        > ReadAdministratorCandidatesAsync(CancellationToken ct) =>
            throw new NotSupportedException();
    }
}
