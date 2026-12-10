using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Domain.UnitTests;

public sealed class LearningProfileTests
{
    private static LearningProfile Create() => LearningProfile.Create(Guid.NewGuid(), ProficiencyLevel.A1, " Travel ", null,
        15, "Asia/Ho_Chi_Minh", "ShowName", " Alias ", Guid.NewGuid(), DateTimeOffset.UnixEpoch);

    [Fact]
    public void Valid_profile_trims_strings_and_changes_revision()
    {
        var profile = Create();
        Assert.Equal("Travel", profile.Goal);
        Assert.Equal("Alias", profile.LeaderboardDisplayName);
        var revision = Guid.NewGuid();
        profile.ChangePreferences(ProficiencyLevel.C2, "Work", "UK", 180, "Europe/London", "Anonymous", null, revision, DateTimeOffset.UnixEpoch);
        Assert.Equal(revision, profile.Rev);
        Assert.Equal(ProficiencyLevel.C2, profile.Level);
        Assert.Equal("Anonymous", profile.LeaderboardDisplayMode);
        Assert.Null(profile.LeaderboardDisplayName);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(181)]
    public void Invalid_minutes_leave_profile_unchanged(int minutes)
    {
        var profile = Create();
        var revision = profile.Rev;
        Assert.Throws<DomainException>(() => profile.ChangePreferences(ProficiencyLevel.B2, "Work", "US", minutes,
            "UTC", "Anonymous", null, Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Equal(revision, profile.Rev);
        Assert.Equal("Travel", profile.Goal);
        Assert.Equal(15, profile.DailyMinutes);
    }

    [Theory]
    [InlineData("", null, "ShowName")]
    [InlineData("Goal", "AU", "ShowName")]
    [InlineData("Goal", null, "OptOut")]
    public void Invalid_preferences_rejected(string goal, string? accent, string mode)
    {
        Assert.Throws<DomainException>(() => LearningProfile.Create(Guid.NewGuid(), ProficiencyLevel.A1, goal, accent,
            5, "UTC", mode, null, Guid.NewGuid(), DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void Invalid_level_and_overlong_alias_rejected()
    {
        var profile = Create();
        Assert.Throws<DomainException>(() => profile.ChangePreferences((ProficiencyLevel)999, "Goal", null, 5, "UTC",
            "ShowName", null, Guid.NewGuid(), DateTimeOffset.UnixEpoch));
        Assert.Throws<DomainException>(() => profile.ChangePreferences(ProficiencyLevel.A1, "Goal", null, 5, "UTC",
            "ShowName", new string('x', 41), Guid.NewGuid(), DateTimeOffset.UnixEpoch));
    }
}
