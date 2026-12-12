using EStudy.Application.Identity;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using static EStudy.Application.SelfStudy.Profiles.LearnerStudyProfilePolicy;
using static EStudy.Domain.SelfStudy.StudyCalendar;

namespace EStudy.Application.SelfStudy.Profiles;

public sealed class LearnerStudyProfileService(
    ILearnerStudyProfileStore profiles,
    ILearningProfileRepository learningProfiles,
    ILearnerStudyPreferencePersistence persistence,
    TimeProvider clock
) : ILearnerStudyPreferences, IStudyAttendance
{
    public async Task SavePreferencesAsync(
        Guid learnerId,
        StudyPreferences request,
        CancellationToken ct
    )
    {
        Validate(request);
        await using var transaction = await persistence.BeginAsync(
            learnerId,
            ct
        );
        var learning = await learningProfiles.FindAsync(learnerId, ct);
        if (learning?.Rev != request.Revision)
            throw PreferenceConflict();
        var minutesChanged =
            learning is not null && learning.DailyMinutes != request.Minutes;
        var profile = await profiles.LoadAsync(learnerId, ct);
        var preferences = request with
        {
            Name = request.Name!.Trim(),
            Onboarded = true,
            Revision = null,
        };
        var level = Enum.Parse<ProficiencyLevel>(preferences.Level);
        var accent = preferences.Accent == "Anh-Anh" ? "UK" : "US";
        var now = clock.GetUtcNow();
        try
        {
            if (learning is null)
                learningProfiles.Add(
                    LearningProfile.Create(
                        learnerId,
                        level,
                        preferences.Goal,
                        accent,
                        preferences.Minutes,
                        "Asia/Ho_Chi_Minh",
                        "Anonymous",
                        null,
                        Guid.NewGuid(),
                        now
                    )
                );
            else
                learning.ChangePreferences(
                    level,
                    preferences.Goal,
                    accent,
                    preferences.Minutes,
                    learning.TimeZoneId,
                    learning.LeaderboardDisplayMode,
                    learning.LeaderboardDisplayName,
                    Guid.NewGuid(),
                    now
                );
            await persistence.UpdateDisplayNameAsync(
                learnerId,
                preferences.Name,
                now,
                ct
            );
        }
        catch (DomainException)
        {
            throw SelfStudyErrors.Invalid(
                "Kiểm tra lại mục tiêu, thời lượng học và thông tin hiển thị."
            );
        }
        await profiles.StageAsync(
            learnerId,
            profile with
            {
                Preferences = preferences,
            },
            ct
        );
        if (
            !await persistence.TrySavePreferencesAsync(
                learnerId,
                now,
                minutesChanged,
                learning is null,
                ct
            )
        )
            throw PreferenceConflict();
        await transaction.CommitAsync(ct);
    }

    public async Task CheckInAsync(Guid learnerId, CancellationToken ct)
    {
        await using var transaction = await persistence.BeginAsync(
            learnerId,
            ct
        );
        var profile = await profiles.LoadAsync(learnerId, ct);
        RequireOnboarded(profile);
        profile.CheckIns = profile
            .CheckIns.Append(Day(clock.GetUtcNow()))
            .Distinct()
            .OrderDescending()
            .Take(366)
            .ToArray();
        await profiles.StageAsync(learnerId, profile, ct);
        await persistence.SaveAttendanceAsync(ct);
        await transaction.CommitAsync(ct);
    }
}
