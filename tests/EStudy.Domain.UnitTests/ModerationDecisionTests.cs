using EStudy.Domain.Common;
using EStudy.Domain.Governance;

namespace EStudy.Domain.UnitTests;

public sealed class ModerationDecisionTests
{
    [Theory]
    [InlineData(ModerationStage.Open, ModerationAction.Assign, ModerationStage.Assigned)]
    [InlineData(ModerationStage.Assigned, ModerationAction.Assign, ModerationStage.Assigned)]
    [InlineData(ModerationStage.Assigned, ModerationAction.Investigate, ModerationStage.Assigned)]
    [InlineData(ModerationStage.Assigned, ModerationAction.Resolve, ModerationStage.Resolved)]
    [InlineData(ModerationStage.Assigned, ModerationAction.Dismiss, ModerationStage.Dismissed)]
    public void AllowedTransitions(ModerationStage from, ModerationAction action, ModerationStage to)
    {
        var decision = Decision(action);
        Assert.Equal(to, decision.NextStage(from, decision.ExpectedRevision));
    }

    [Theory]
    [InlineData(ModerationStage.Resolved, ModerationAction.Assign)]
    [InlineData(ModerationStage.Resolved, ModerationAction.Resolve)]
    [InlineData(ModerationStage.Dismissed, ModerationAction.Investigate)]
    [InlineData(ModerationStage.Dismissed, ModerationAction.Dismiss)]
    public void TerminalReportsRejectMutation(ModerationStage stage, ModerationAction action)
    {
        var decision = Decision(action);
        Assert.Equal("reports.terminal_state", Assert.Throws<DomainException>(() => decision.NextStage(stage, decision.ExpectedRevision)).Code);
    }

    [Fact]
    public void StaleRevisionRejectsEvenOtherwiseLegalDecision()
    {
        var decision = Decision(ModerationAction.Resolve);
        Assert.Equal("reports.concurrent_update", Assert.Throws<DomainException>(() => decision.NextStage(ModerationStage.Assigned, Guid.NewGuid())).Code);
    }

    [Theory]
    [InlineData(ModerationStage.Open, ModerationAction.Investigate)]
    [InlineData(ModerationStage.Open, ModerationAction.Resolve)]
    public void InvalidTransitionsAreRejected(ModerationStage stage, ModerationAction action)
    {
        var decision = Decision(action);
        Assert.Equal("reports.invalid_transition", Assert.Throws<DomainException>(() => decision.NextStage(stage, decision.ExpectedRevision)).Code);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void EveryDecisionNeedsReason(string? reason)
    {
        foreach (var action in Enum.GetValues<ModerationAction>())
        {
            var error = Assert.Throws<DomainException>(() => ModerationDecision.Create(action, Guid.NewGuid(), reason,
                action is ModerationAction.Resolve or ModerationAction.Dismiss ? "Outcome" : null,
                action == ModerationAction.Assign ? Guid.NewGuid() : null));
            Assert.Equal("reports.reason_required", error.Code);
        }
    }

    [Theory]
    [InlineData(ModerationAction.Resolve)]
    [InlineData(ModerationAction.Dismiss)]
    public void TerminalDecisionNeedsOutcome(ModerationAction action)
    {
        Assert.Equal("reports.outcome_required", Assert.Throws<DomainException>(() =>
            ModerationDecision.Create(action, Guid.NewGuid(), "Reason", " ", null)).Code);
    }

    [Fact]
    public void RejectsInvalidPayloadAndNormalizesText()
    {
        var revision = Guid.NewGuid();
        Assert.Equal("reports.invalid_assignee", Assert.Throws<DomainException>(() =>
            ModerationDecision.Create(ModerationAction.Assign, revision, "Reason", null, Guid.Empty)).Code);
        Assert.Equal("reports.invalid_decision", Assert.Throws<DomainException>(() =>
            ModerationDecision.Create(ModerationAction.Investigate, Guid.Empty, "Reason", null, null)).Code);
        Assert.Equal("reports.invalid_decision", Assert.Throws<DomainException>(() =>
            ModerationDecision.Create(ModerationAction.Investigate, revision, "Reason", "Outcome", null)).Code);
        Assert.Equal("reports.invalid_text", Assert.Throws<DomainException>(() =>
            ModerationDecision.Create(ModerationAction.Resolve, revision, new string('x', 2001), "Outcome", null)).Code);
        var decision = ModerationDecision.Create(ModerationAction.Resolve, revision, " Reason ", " Outcome ", null);
        Assert.Equal("Reason", decision.Reason);
        Assert.Equal("Outcome", decision.Outcome);
        Assert.Equal(revision, decision.ExpectedRevision);
    }

    private static ModerationDecision Decision(ModerationAction action) =>
        ModerationDecision.Create(action, Guid.NewGuid(), "Reason",
            action is ModerationAction.Resolve or ModerationAction.Dismiss ? "Outcome" : null,
            action == ModerationAction.Assign ? Guid.NewGuid() : null);
}
