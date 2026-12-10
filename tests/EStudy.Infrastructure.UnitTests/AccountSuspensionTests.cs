using EStudy.Application.Common;
using EStudy.Infrastructure.Identity;

namespace EStudy.Infrastructure.UnitTests;

public sealed class AccountSuspensionTests
{
    [Fact]
    public void SuspendAndReinstateUseRevisionAndPreserveAccountIdentity()
    {
        var now = DateTimeOffset.UtcNow;
        var id = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var account = AccountState.NewLearner(id, "Learner", now);
        var rev = account.Rev;
        account.ChangeSuspension(actor, rev, true, " reviewed ", now.AddMinutes(1));
        Assert.True(account.IsSuspended);
        Assert.Equal("reviewed", account.Reason);
        Assert.Equal(actor, account.SuspendedBy);
        Assert.NotEqual(rev, account.Rev);
        Assert.Throws<UseCaseException>(() => account.ChangeSuspension(actor, rev, false, "review", now));
        account.ChangeSuspension(actor, account.Rev, false, "resolved", now.AddMinutes(2));
        Assert.False(account.IsSuspended);
        Assert.Null(account.SuspendedAt);
        Assert.Null(account.SuspendedBy);
        Assert.Null(account.Reason);
        Assert.Equal(id, account.UserId);
        Assert.Equal("Learner", account.AccountKind);
        Assert.Equal("Active", account.ActivationState);
        Assert.Equal(now, account.ActivatedAt);
    }

    [Fact]
    public void DeniedTransitionDoesNotChangeRevisionOrState()
    {
        var now = DateTimeOffset.UtcNow;
        var id = Guid.NewGuid();
        var account = AccountState.NewLearner(id, null, now);
        var rev = account.Rev;
        Assert.Throws<UseCaseException>(() => account.ChangeSuspension(id, rev, true, "reason", now));
        Assert.Throws<UseCaseException>(() => account.ChangeSuspension(Guid.NewGuid(), rev, true, " ", now));
        Assert.Throws<UseCaseException>(() => account.ChangeSuspension(Guid.NewGuid(), rev, false, "reason", now));
        Assert.Equal(rev, account.Rev);
        Assert.False(account.IsSuspended);
    }
}
