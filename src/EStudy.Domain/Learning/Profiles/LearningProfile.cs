using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.Learning;

public sealed class LearningProfile
{
    private LearningProfile() { }

    public Guid UserId { get; private set; }
    public ProficiencyLevel Level { get; private set; }
    public string Goal { get; private set; } = null!;
    public string? Accent { get; private set; }
    public int DailyMinutes { get; private set; }
    public string TimeZoneId { get; private set; } = null!;
    public string LeaderboardDisplayMode { get; private set; } = null!;
    public string? LeaderboardDisplayName { get; private set; }
    public Guid Rev { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static LearningProfile Create(
        Guid userId,
        ProficiencyLevel level,
        string? goal,
        string? accent,
        int minutes,
        string? timeZoneId,
        string? displayMode,
        string? displayName,
        Guid revision,
        DateTimeOffset now
    )
    {
        if (userId == Guid.Empty)
            throw new DomainException(
                "profile.invalid_user",
                "Account is required."
            );
        var profile = new LearningProfile { UserId = userId };
        profile.ChangePreferences(
            level,
            goal,
            accent,
            minutes,
            timeZoneId,
            displayMode,
            displayName,
            revision,
            now
        );
        return profile;
    }

    public void ChangePreferences(
        ProficiencyLevel level,
        string? goal,
        string? accent,
        int minutes,
        string? timeZoneId,
        string? displayMode,
        string? displayName,
        Guid revision,
        DateTimeOffset now
    )
    {
        var validatedGoal = goal?.Trim();
        var validatedName = displayName?.Trim();
        if (!Enum.IsDefined(level))
            throw new DomainException("profile.invalid_level", "Choose A1–C2.");
        if (
            string.IsNullOrEmpty(validatedGoal)
            || validatedGoal.Length > 500
            || validatedGoal.Any(char.IsControl)
        )
            throw new DomainException(
                "profile.invalid_goal",
                "Choose or enter a goal (1–500 characters)."
            );
        if (accent is not (null or "US" or "UK"))
            throw new DomainException(
                "profile.invalid_accent",
                "Choose US, UK or no preference."
            );
        if (minutes is < 5 or > 180)
            throw new DomainException(
                "profile.invalid_minutes",
                "Choose 5–180 minutes."
            );
        if (
            string.IsNullOrWhiteSpace(timeZoneId)
            || timeZoneId.Length > 128
            || timeZoneId.Any(char.IsControl)
        )
            throw new DomainException(
                "profile.invalid_timezone",
                "Choose a valid IANA timezone."
            );
        if (displayMode is not ("ShowName" or "Anonymous"))
            throw new DomainException(
                "profile.invalid_privacy",
                "Choose ShowName or Anonymous."
            );
        if (
            validatedName is { Length: > 40 }
            || (validatedName?.Any(char.IsControl) ?? false)
        )
            throw new DomainException(
                "profile.invalid_alias",
                "Display name must be at most 40 characters."
            );
        if (revision == Guid.Empty || revision == Rev)
            throw new DomainException(
                "profile.invalid_revision",
                "A new revision is required."
            );

        Level = level;
        Goal = validatedGoal;
        Accent = accent;
        DailyMinutes = minutes;
        TimeZoneId = timeZoneId;
        LeaderboardDisplayMode = displayMode;
        LeaderboardDisplayName = string.IsNullOrEmpty(validatedName)
            ? null
            : validatedName;
        Rev = revision;
        UpdatedAt = now.ToUniversalTime();
    }
}
