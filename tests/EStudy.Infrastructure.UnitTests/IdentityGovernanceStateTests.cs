using EStudy.Application.Identity;
using EStudy.Infrastructure.Identity;

namespace EStudy.Infrastructure.UnitTests;

public sealed class IdentityGovernanceStateTests
{
    [Fact]
    public void MissingScopeIsDenyAndEpochNeverReusedAfterScopeRegrant()
    {
        var state = new AccountGovernanceState(Guid.NewGuid());
        Assert.Equal(0L, state.AuthorizationEpoch);
        Assert.False(state.AllLearners);
        Assert.False(state.AllTeachers);
        state.ChangeScopes(true, false);
        Assert.Equal(1L, state.AuthorizationEpoch);
        state.ChangeScopes(false, false);
        state.ChangeScopes(true, false);
        Assert.Equal(3L, state.AuthorizationEpoch);
        state.ChangeScopes(true, false);
        Assert.Equal(3L, state.AuthorizationEpoch);
        state.Advance();
        Assert.Equal(4L, state.AuthorizationEpoch);
    }

    [Fact]
    public void ExplicitGrantRequiresNewExactCodeAndProvenance()
    {
        var id = Guid.NewGuid();
        var actor = Guid.NewGuid();
        var now = DateTimeOffset.UtcNow;
        var grant = new GovernedRoleGrant(id, Permissions.SuspendUsers, actor, now);
        Assert.Equal(Permissions.SuspendUsers, grant.PermissionCode);
        Assert.Equal(actor, grant.GrantedBy);
        Assert.Throws<ArgumentException>(() => new GovernedRoleGrant(id, "Users.Suspend", actor, now));
        Assert.Throws<ArgumentException>(() => new GovernedRoleGrant(id, Permissions.AdminAccess, actor, now));
        Assert.Throws<ArgumentException>(() => new GovernedRoleGrant(id, Permissions.SuspendUsers, Guid.Empty, now));
    }

    [Fact]
    public void ArchiveIsTerminalAndKeepsIdentity()
    {
        var id = Guid.NewGuid();
        var state = new RoleGovernanceState(id);
        var now = DateTimeOffset.UtcNow;
        Assert.Null(state.ArchivedAt);
        state.Archive(now);
        Assert.Equal(now, state.ArchivedAt);
        Assert.Equal(id, state.RoleId);
        Assert.Throws<InvalidOperationException>(() => state.Archive(now.AddHours(1)));
    }
}
