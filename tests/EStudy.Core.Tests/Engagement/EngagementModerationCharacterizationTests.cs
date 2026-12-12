using EStudy.Application.Identity;
using EStudy.Core.Tests.Shared;
using EStudy.Domain.Common;
using EStudy.Domain.Engagement;
using static EStudy.Core.Tests.Shared.TestAssert;

namespace EStudy.Core.Tests.Engagement;

internal static class EngagementModerationCharacterizationTests
{
    internal static Task<int> RunAsync() =>
        TestCaseRunner.RunAsync(
            "Engagement moderation characterization",
            (
                "Moderation page validation and grants run before reading ledger data",
                ReadPage
            ),
            (
                "Moderation commands lock governance then learner before current authority",
                AuthorityOrdering
            ),
            (
                "Invalid moderation reason fails before opening a transaction",
                ValidationBeforeTransaction
            ),
            (
                "Reversal validates the original grant before a request replay",
                OriginalBeforeReplay
            ),
            (
                "Reversal preserves original occurrence time, exact audit and replay",
                ReversalPreservation
            ),
            (
                "Existing reversal, future occurrence and duplicate save fail without commit",
                ReversalFailures
            ),
            (
                "Exclusion replay and reinstatement preserve the append-only event chain",
                ExclusionChain
            ),
            (
                "Moderation requires a learner-only target and recent authority",
                ScopeAndStepUp
            )
        );

    private static async Task ReadPage()
    {
        var environment = new InMemoryEngagementModeration();
        await UseCaseErrorAsync(400, "identity.invalid_page", () =>
            environment.Service.ReadAsync(environment.LearnerId, 0, default)
        );
        Equal(0, environment.Events.Count);
        environment.Grants.Clear();
        environment.Grants.Add(Permissions.AdminAccess);
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            environment.Service.ReadAsync(environment.LearnerId, 1, default)
        );
        Equal(
            false,
            environment.Events.Any(value =>
                value.StartsWith("page:", StringComparison.Ordinal)
            )
        );
        environment.Grants.Add(Permissions.ReverseXp);
        for (var i = 0; i < 31; i++)
            environment.PageGrants.Add(
                new(
                    Guid.NewGuid(),
                    "LessonCompleted",
                    20,
                    InMemoryEngagementModeration.Now.AddMinutes(-i),
                    false
                )
            );
        var view = await environment.Service.ReadAsync(
            environment.LearnerId,
            1,
            default
        );
        Equal(30, view.Grants.Count);
        Equal(true, view.HasMore);
        Equal(false, environment.Events.Contains("study-day-lock"));
        Equal(true, environment.Transactions[^1].Committed);
    }

    private static async Task AuthorityOrdering()
    {
        var environment = new InMemoryEngagementModeration();
        await environment.Service.ReverseAsync(
            environment.LearnerId,
            environment.Original.Id,
            Guid.NewGuid(),
            "reason",
            default
        );
        Equal(
            "ticket,security,study-day-lock,authority:transaction,proof,account,grants,target:state,target:profile,target:grants,original",
            string.Join(',', environment.Events.Take(11))
        );
        var revoked = new InMemoryEngagementModeration();
        revoked.Grants.Remove(Permissions.ReverseXp);
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            revoked.Service.ReverseAsync(
                revoked.LearnerId,
                revoked.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        Equal(true, revoked.Events.Contains("study-day-lock"));
        Equal(false, revoked.Events.Contains("original"));
        Equal(false, revoked.Transactions.Single().Committed);
    }

    private static async Task ValidationBeforeTransaction()
    {
        var environment = new InMemoryEngagementModeration();
        await DomainError("engagement.invalid_moderation", () =>
            environment.Service.ReverseAsync(
                environment.LearnerId,
                environment.Original.Id,
                Guid.Empty,
                "reason",
                default
            )
        );
        Equal("ticket", string.Join(',', environment.Events));
        environment.Ticket = null;
        await UseCaseErrorAsync(403, "identity.governance_forbidden", () =>
            environment.Service.ChangeAsync(
                environment.LearnerId,
                Guid.NewGuid(),
                null,
                true,
                "",
                default
            )
        );
        Equal(0, environment.Transactions.Count);
    }

    private static async Task OriginalBeforeReplay()
    {
        var environment = new InMemoryEngagementModeration();
        environment.Original = environment.Original with
        {
            Kind = XpGrantKind.Reversal,
            Delta = -20,
        };
        environment.ReplayOverride = environment.Original;
        await DomainError("engagement.invalid_original_grant", () =>
            environment.Service.ReverseAsync(
                environment.LearnerId,
                environment.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        Equal(false, environment.Events.Contains("replay:reversal"));
        Equal(false, environment.Transactions.Single().Committed);
    }

    private static async Task ReversalPreservation()
    {
        var environment = new InMemoryEngagementModeration();
        var request = Guid.NewGuid();
        var first = await environment.Service.ReverseAsync(
            environment.LearnerId,
            environment.Original.Id,
            request,
            " reason ",
            default
        );
        Equal(-20, first.Delta);
        Equal(environment.Original.OccurredAt, first.OccurredAt);
        var write = environment.Reversals.Single();
        Equal(InMemoryEngagementModeration.Now, write.RecordedAt);
        Equal(
            "xp-reversal:" + environment.Original.Id.ToString("D"),
            write.Reversal.SourceKey
        );
        Equal("reason", write.Reversal.Reason);
        var audit = environment.Audits.Single();
        Equal("engagement.xp.reverse", audit.Action);
        Equal(environment.Original.Id, audit.TargetId);
        Equal(first.Id, audit.CorrelationId);
        Equal(first.Id, (Guid)audit.Details["reversalId"]!);
        var replay = await environment.Service.ReverseAsync(
            environment.LearnerId,
            environment.Original.Id,
            request,
            "reason",
            default
        );
        Equal(first, replay);
        Equal(1, environment.Saves);
        await UseCaseErrorAsync(409, "engagement.moderation_conflict", () =>
            environment.Service.ReverseAsync(
                environment.LearnerId,
                environment.Original.Id,
                request,
                "other",
                default
            )
        );
        Equal(1, environment.Audits.Count);
    }

    private static async Task ReversalFailures()
    {
        var existing = new InMemoryEngagementModeration
        {
            ExistingReversal = true,
        };
        await UseCaseErrorAsync(409, "engagement.moderation_conflict", () =>
            existing.Service.ReverseAsync(
                existing.LearnerId,
                existing.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        Equal(0, existing.Saves);
        var future = new InMemoryEngagementModeration();
        future.Original = future.Original with
        {
            OccurredAt = InMemoryEngagementModeration.Now.AddTicks(1),
        };
        await ThrowsAsync<InvalidOperationException>(() =>
            future.Service.ReverseAsync(
                future.LearnerId,
                future.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        Equal(0, future.Reversals.Count);
        var failure = new InMemoryEngagementModeration { SaveSucceeds = false };
        await UseCaseErrorAsync(409, "engagement.moderation_conflict", () =>
            failure.Service.ReverseAsync(
                failure.LearnerId,
                failure.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        Equal(
            true,
            failure.Events.IndexOf("tracking:clear")
                < failure.Events.IndexOf("rollback")
        );
        Equal(0, failure.Reversals.Count);
        Equal(0, failure.Audits.Count);
        Equal(true, failure.Transactions.Single().Disposed);
        Equal(false, failure.Transactions.Single().Committed);
    }

    private static async Task ExclusionChain()
    {
        var environment = new InMemoryEngagementModeration();
        await UseCaseErrorAsync(409, "engagement.moderation_conflict", () =>
            environment.Service.ChangeAsync(
                environment.LearnerId,
                Guid.NewGuid(),
                null,
                false,
                "reason",
                default
            )
        );
        var request = Guid.NewGuid();
        var excluded = await environment.Service.ChangeAsync(
            environment.LearnerId,
            request,
            null,
            true,
            " reason ",
            default
        );
        Equal(true, excluded.Excluded);
        var replay = await environment.Service.ChangeAsync(
            environment.LearnerId,
            request,
            null,
            true,
            "reason",
            default
        );
        Equal(excluded, replay);
        Equal(1, environment.Saves);
        await UseCaseErrorAsync(409, "engagement.moderation_conflict", () =>
            environment.Service.ChangeAsync(
                environment.LearnerId,
                Guid.NewGuid(),
                null,
                false,
                "reason",
                default
            )
        );
        var reinstated = await environment.Service.ChangeAsync(
            environment.LearnerId,
            Guid.NewGuid(),
            excluded.Id,
            false,
            "approved",
            default
        );
        Equal(false, reinstated.Excluded);
        Equal<Guid?>(
            excluded.Id,
            environment.Exclusions.Last().PreviousEventId
        );
        Equal(
            "engagement.leaderboard.reinstate",
            environment.Audits.Last().Action
        );
        Equal(environment.LearnerId, environment.Audits.Last().TargetId);
        Equal(
            excluded.Id,
            (Guid)environment.Audits.Last().Details["previousEventId"]!
        );
    }

    private static async Task ScopeAndStepUp()
    {
        var environment = new InMemoryEngagementModeration();
        environment.Scopes.Clear();
        await UseCaseErrorAsync(404, "engagement.learner_not_found", () =>
            environment.Service.ReverseAsync(
                environment.LearnerId,
                environment.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        Equal(false, environment.Events.Contains("target:state"));
        var elevatedTarget = new InMemoryEngagementModeration();
        elevatedTarget.TargetGrants.Add(Permissions.AdminAccess);
        await UseCaseErrorAsync(404, "engagement.learner_not_found", () =>
            elevatedTarget.Service.ReverseAsync(
                elevatedTarget.LearnerId,
                elevatedTarget.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        var old = new InMemoryEngagementModeration();
        old.Proof = old.Proof with
        {
            StepUpAt = InMemoryEngagementModeration.Now.AddMinutes(-5),
        };
        await UseCaseErrorAsync(403, "identity.step_up_required", () =>
            old.Service.ReverseAsync(
                old.LearnerId,
                old.Original.Id,
                Guid.NewGuid(),
                "reason",
                default
            )
        );
        Equal(false, old.Events.Contains("target:state"));
    }

    private static async Task DomainError(string code, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (DomainException error)
        {
            Equal(code, error.Code);
            return;
        }
        throw new InvalidOperationException("Expected domain error " + code);
    }
}
