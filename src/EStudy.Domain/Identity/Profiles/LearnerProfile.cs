using EStudy.Domain.Common;

namespace EStudy.Domain.Identity.Profiles;

public sealed class LearnerProfile
{
    private LearnerProfile() { }

    public Guid UserId { get; private set; }
    public byte? CurrentLevel { get; private set; }
    public byte? TargetLevel { get; private set; }
    public string? Goal { get; private set; }
    public short MinutesPerDay { get; private set; }
    public string Accent { get; private set; } = null!;
    public string TimeZoneId { get; private set; } = null!;
    public bool InRanking { get; private set; }
    public bool AllowFriendRequests { get; private set; }
    public DateTime OnboardedAt { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static LearnerProfile Onboard(
        Guid userId,
        LearnerPreferences settings,
        DateTime utc
    )
    {
        if (userId == Guid.Empty || utc.Kind != DateTimeKind.Utc)
            throw new DomainException(
                "learner.invalid",
                "A user and UTC onboarding time are required."
            );
        var profile = new LearnerProfile { UserId = userId, OnboardedAt = utc };
        profile.Change(settings);
        return profile;
    }

    public void Change(LearnerPreferences settings)
    {
        if (
            settings.CurrentLevel is < 1 or > 6
            || settings.TargetLevel < settings.CurrentLevel
            || settings.TargetLevel is 0 or > 6
            || (settings.CurrentLevel != null && settings.TargetLevel == null)
            || settings.MinutesPerDay is < 5 or > 480
            || settings.Accent is not ("US" or "UK")
            || settings.Goal?.Length > 240
            || string.IsNullOrWhiteSpace(settings.TimeZoneId)
            || settings.TimeZoneId.Length > 80
            || !TimeZoneInfo.TryFindSystemTimeZoneById(
                settings.TimeZoneId,
                out var zone
            )
            || (!zone.HasIanaId && zone.Id != "UTC")
        )
            throw new DomainException(
                "learner.invalid_preferences",
                "Check CEFR, minutes, accent and IANA time zone."
            );
        CurrentLevel = settings.CurrentLevel;
        TargetLevel = settings.TargetLevel;
        MinutesPerDay = settings.MinutesPerDay;
        Accent = settings.Accent;
        Goal = settings.Goal?.Trim();
        TimeZoneId = zone.Id;
        InRanking = settings.InRanking;
        AllowFriendRequests = settings.AllowFriendRequests;
    }
}
