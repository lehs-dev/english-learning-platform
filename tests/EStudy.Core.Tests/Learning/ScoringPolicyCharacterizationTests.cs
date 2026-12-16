using EStudy.Core.Tests.Shared;
using EStudy.Domain.Learning;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Learning;

internal static class ScoringPolicyCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Scoring policy characterization",
            (
                "Policy activation flushes retirement before activating the replacement",
                ActivationOrder
            ),
            (
                "Policy activation rejects a stale expected active revision before writes",
                StaleActive
            ),
            (
                "Unapproved policy cannot retire the current active policy",
                Unapproved
            ),
            (
                "A failed replacement flush rolls back retirement and audit",
                FailedReplacement
            ),
            (
                "Policy mutation checks expected account before acquiring its write lock",
                ChangedAccount
            ),
            (
                "Policy list authorizes before validating page bounds",
                InvalidPage
            ),
            (
                "Policy draft uses the next stored version number and records the command reason",
                CreateDraft
            )
        );

    private static async Task ActivationOrder()
    {
        var context = new ScoringPolicyTestContext();
        var command = context.Activation;
        var result = await context.Service.ChangeAsync(
            "activate",
            context.Pending.Id,
            command,
            default
        );
        Equal("Active", result.Status);
        Equal(
            "begin,proof,policy-lock,flush:Retired/Approved,audit,flush:Retired/Active,commit",
            string.Join(",", context.Events)
        );
        Equal(context.Active.Id, context.Audits.Single().PreviousActiveId);
        Equal(command.Revision, context.Audits.Single().PreviousRevision);
    }

    private static async Task StaleActive()
    {
        var context = new ScoringPolicyTestContext();
        await UseCaseErrorAsync(409, "policy.stale_revision", () =>
            context.Service.ChangeAsync(
                "activate",
                context.Pending.Id,
                context.Activation with
                {
                    ExpectedActiveRevision = Guid.NewGuid(),
                },
                default
            )
        );
        Equal(0, context.Saves);
        Equal(ScoringPolicyStatus.Active, context.Active.Status);
        Equal(ScoringPolicyStatus.Approved, context.Pending.Status);
    }

    private static async Task Unapproved()
    {
        var context = new ScoringPolicyTestContext();
        var draft = ScoringPolicyVersion.Create(
            context.ActorId,
            4,
            70,
            ScoringPolicyTestContext.Now
        );
        context.Policies.Add(draft);
        await UseCaseErrorAsync(409, "policy.invalid_transition", () =>
            context.Service.ChangeAsync(
                "activate",
                draft.Id,
                context.Activation with
                {
                    Revision = draft.Revision,
                },
                default
            )
        );
        Equal(0, context.Saves);
        Equal(ScoringPolicyStatus.Active, context.Active.Status);
    }

    private static async Task FailedReplacement()
    {
        var context = new ScoringPolicyTestContext { FailSaveNumber = 2 };
        await ThrowsAsync<InvalidOperationException>(() =>
            context.Service.ChangeAsync(
                "activate",
                context.Pending.Id,
                context.Activation,
                default
            )
        );
        Equal(ScoringPolicyStatus.Active, context.Persisted[context.Active.Id]);
        Equal(
            ScoringPolicyStatus.Approved,
            context.Persisted[context.Pending.Id]
        );
        Equal(0, context.Audits.Count);
        Equal(false, context.Transaction!.Committed);
        Equal("rollback", context.Events[^1]);
    }

    private static async Task ChangedAccount()
    {
        var context = new ScoringPolicyTestContext();
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            context.Service.ChangeAsync(
                "activate",
                context.Pending.Id,
                context.Activation with
                {
                    AccountId = Guid.NewGuid(),
                },
                default
            )
        );
        Equal(false, context.Events.Contains("policy-lock"));
        Equal(0, context.Saves);
    }

    private static async Task InvalidPage()
    {
        var context = new ScoringPolicyTestContext();
        await UseCaseErrorAsync(400, "policy.invalid_page", () =>
            context.Service.ListAsync(0, default)
        );
        Equal("begin,proof,rollback", string.Join(",", context.Events));
    }

    private static async Task CreateDraft()
    {
        var context = new ScoringPolicyTestContext();
        var result = await context.Service.ChangeAsync(
            "create",
            null,
            new(context.ActorId, null, 65, "Reviewed threshold"),
            default
        );
        Equal(4, result.VersionNumber);
        Equal("Draft", result.Status);
        Equal("Reviewed threshold", context.Audits.Single().Reason);
        Equal(true, context.Transaction!.Committed);
    }
}
