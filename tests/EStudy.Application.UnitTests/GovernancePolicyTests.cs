using EStudy.Application.Common;
using EStudy.Application.Identity;

namespace EStudy.Application.UnitTests;

public sealed class GovernancePolicyTests
{
    private static string[] Super => GovernancePolicy.ProtectedCapabilities.ToArray();

    [Fact]
    public void StructuralEligibilityRequiresAllSevenExactCapabilitiesAndEligibleAccount()
    {
        Assert.Equal(7, Super.Length);
        Assert.True(GovernancePolicy.IsStructuralSuperAdmin(Super, true, false, true));
        foreach (var missing in Super)
            Assert.False(GovernancePolicy.IsStructuralSuperAdmin(Super.Where(code => code != missing), true, false, true));
        Assert.False(GovernancePolicy.IsStructuralSuperAdmin(Super.Select(code => code.ToUpperInvariant()), true, false, true));
        Assert.False(GovernancePolicy.IsStructuralSuperAdmin(Super, false, false, true));
        Assert.False(GovernancePolicy.IsStructuralSuperAdmin(Super, true, true, true));
        Assert.False(GovernancePolicy.IsStructuralSuperAdmin(Super, true, false, false));
        Assert.Throws<UseCaseException>(() => GovernancePolicy.RequireLastStructuralSuperAdmin(0));
        GovernancePolicy.RequireLastStructuralSuperAdmin(1);
    }

    [Fact]
    public void DelegationRequiresCurrentGrantAndRejectsEveryProtectedCapability()
    {
        var grants = Super.Append(Permissions.Create).ToArray();
        Assert.True(GovernancePolicy.CanDelegate(grants, [Permissions.Create]));
        Assert.False(GovernancePolicy.CanDelegate(grants, [Permissions.Publish]));
        Assert.False(GovernancePolicy.CanDelegate(grants, ["Content.Create"]));
        Assert.False(GovernancePolicy.CanDelegate(grants, ["unknown"]));
        foreach (var protectedCode in Super)
            Assert.False(GovernancePolicy.CanDelegate(grants, [Permissions.Create, protectedCode]));
    }

    [Fact]
    public void ExplicitAccountScopeAndAdminProtectionAreIndependentOfKind()
    {
        string[] actor = [Permissions.AdminAccess, Permissions.SuspendUsers];
        HashSet<UserManagementScope> learnerScope = [UserManagementScope.AllLearners];
        HashSet<UserManagementScope> noScope = [];
        Assert.True(GovernancePolicy.CanManageAccount(actor, false, learnerScope, [], "Learner", true, false));
        Assert.False(GovernancePolicy.CanManageAccount(actor, false, noScope, [], "Learner", true, false));
        Assert.False(GovernancePolicy.CanManageAccount(actor, false, learnerScope, [], "Teacher", true, false));
        Assert.False(GovernancePolicy.CanManageAccount(actor, false, learnerScope, [], "Learner", false, false));
        Assert.False(GovernancePolicy.CanManageAccount(actor, false, learnerScope, [Permissions.AdminAccess], "Learner", true, false));
        Assert.False(GovernancePolicy.CanManageAccount(actor, false, learnerScope, [], "Admin", true, false));
        Assert.True(GovernancePolicy.CanManageAccount(Super, true, noScope, [Permissions.AdminAccess], "Teacher", true, false));
        Assert.False(GovernancePolicy.CanManageAccount(Super, true, noScope, [], "Admin", true, true));
    }
}
