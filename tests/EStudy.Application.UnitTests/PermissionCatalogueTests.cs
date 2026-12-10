using EStudy.Application.Identity;

namespace EStudy.Application.UnitTests;

public sealed class PermissionCatalogueTests
{
    [Fact]
    public void CatalogueIsUniqueAndPreservesExactStarterRuntimeAllowlist()
    {
        string[] starter = ["admin.access", "content.create", "content.review", "content.approve",
            "content.publish", "content.unpublish", "roles.manage", "roles.assign", "teachers.applications.review"];
        Assert.Equal(starter.OrderBy(x => x, StringComparer.Ordinal), Permissions.All.OrderBy(x => x, StringComparer.Ordinal));
        Assert.Equal(Permissions.Catalogue.Count, Permissions.Catalogue.Distinct(StringComparer.Ordinal).Count());
        Assert.All(starter, code => Assert.True(Permissions.IsCatalogueMember(code)));
        Assert.All(starter, code => Assert.True(Permissions.IsRuntimeSupported(code)));
    }

    [Theory]
    [InlineData("users.suspend")]
    [InlineData("users.reinstate")]
    [InlineData("audit.read")]
    [InlineData("teachers.applications.approve")]
    [InlineData("teachers.assign")]
    [InlineData("content.return")]
    [InlineData("content.scoring.configure")]
    [InlineData("engagement.xp.reverse")]
    [InlineData("engagement.leaderboard.exclude")]
    [InlineData("engagement.leaderboard.reinstate")]
    [InlineData("analytics.read")]
    [InlineData("teachers.analytics.read")]
    [InlineData("reports.read")]
    [InlineData("reports.assign")]
    [InlineData("reports.investigate")]
    [InlineData("reports.resolve")]
    [InlineData("reports.dismiss")]
    [InlineData("system.configure")]
    [InlineData("teachers.activation.reissue")]
    [InlineData("teachers.profiles.review")]
    [InlineData("teachers.profiles.manage-own")]
    [InlineData("teachers.offerings.manage-own")]
    [InlineData("teachers.relationships.manage-own")]
    [InlineData("teachers.progress.read-scoped")]
    public void NewCatalogueCodeIsNotAnEffectiveRuntimeGrant(string code)
    {
        Assert.True(Permissions.IsCatalogueMember(code));
        Assert.False(Permissions.IsRuntimeSupported(code));
    }

    [Fact]
    public void ProfileReviewIsDelegableButOwnProfileTemplateIsNot()
    {
        Assert.True(Permissions.IsGovernedDelegationEnabled(Permissions.TeacherProfileReview));
        Assert.False(Permissions.IsGovernedDelegationEnabled(Permissions.ManageOwnTeacherProfile));
        Assert.False(Permissions.IsGovernedDelegationEnabled(Permissions.ManageOwnTeacherOffering));
        Assert.False(Permissions.IsGovernedDelegationEnabled(Permissions.ManageOwnTeacherRelationships));
        Assert.False(Permissions.IsGovernedDelegationEnabled(Permissions.ReadScopedTeacherProgress));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Admin.Access")]
    [InlineData("audit.read ")]
    [InlineData("unknown.fixture")]
    public void CatalogueAndRuntimeRejectNonExactCodes(string? code)
    {
        Assert.False(Permissions.IsCatalogueMember(code));
        Assert.False(Permissions.IsRuntimeSupported(code));
    }
}
