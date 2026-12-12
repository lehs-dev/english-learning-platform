using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using EStudy.Infrastructure.AcademicDemo.Contracts;
using EStudy.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicStudy;
using static EStudy.Infrastructure.AcademicDemo.StudyCalendar;
using static EStudy.Infrastructure.AcademicDemo.StudyStorage;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed class StudyProfiles(
    StudyDbContext db,
    IStudyPreferenceCommit studyPreferences,
    TimeProvider clock
)
{
    private static readonly string[] Levels =
    [
        "A1",
        "A2",
        "B1",
        "B2",
        "C1",
        "C2",
    ];
    private static readonly string[] Certificates =
    [
        "IELTS",
        "TOEIC",
        "Chưa rõ / Chỉ muốn học",
    ];

    public async Task SavePreferencesAsync(
        Guid learner,
        Preferences input,
        CancellationToken ct
    )
    {
        if (
            !Levels.Contains(input.Level)
            || !Levels.Contains(input.TargetLevel)
            || Array.IndexOf(Levels, input.TargetLevel)
                < Array.IndexOf(Levels, input.Level)
            || !Certificates.Contains(input.Certificate)
            || input.Accent is not ("Anh-Anh" or "Anh-Mỹ")
            || input.Name?.Trim().Length is not (>= 2 and <= 40)
            || input.Name.Any(char.IsControl)
        )
            throw Invalid("Lựa chọn hồ sơ chưa hợp lệ.");
        await using var tx = await db.BeginLearnerUpdateAsync(learner, ct);
        var learning = await db.LearningProfiles.FindAsync([learner], ct);
        if (learning?.Rev != input.Revision)
            throw PreferenceConflict();
        var minutesChanged =
            learning is not null && learning.DailyMinutes != input.Minutes;
        var (row, state) = await LoadAsync(learner, ct);
        var preferences = input with
        {
            Name = input.Name.Trim(),
            Onboarded = true,
            Revision = null,
        };
        var level = Enum.Parse<ProficiencyLevel>(preferences.Level);
        var accent = preferences.Accent == "Anh-Anh" ? "UK" : "US";
        var now = clock.GetUtcNow();
        try
        {
            if (learning is null)
                db.LearningProfiles.Add(
                    LearningProfile.Create(
                        learner,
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
            var account = await db.AccountStates.FindAsync([learner], ct);
            if (account is not null && account.DisplayName != preferences.Name)
                account.ChangeAcademicDisplayName(preferences.Name, now);
        }
        catch (DomainException)
        {
            throw Invalid(
                "Kiểm tra lại mục tiêu, thời lượng học và thông tin hiển thị."
            );
        }
        Save(learner, row, state with { Preferences = preferences });
        try
        {
            if (minutesChanged)
                await studyPreferences.CommitAsync(learner, now, ct);
            else
                await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw PreferenceConflict();
        }
        catch (DbUpdateException error)
            when (learning is null
                && error.InnerException is SqlException { Number: 2601 or 2627 }
            )
        {
            throw PreferenceConflict();
        }
        await tx.CommitAsync(ct);
    }

    internal static Preferences DashboardPreferences(
        Preferences saved,
        LearningProfile? learning
    )
    {
        if (learning is null)
            return saved;
        var level = learning.Level.ToString();
        var target =
            Array.IndexOf(Levels, saved.TargetLevel)
            < Array.IndexOf(Levels, level)
                ? level
                : saved.TargetLevel;
        return saved with
        {
            Level = level,
            TargetLevel = target,
            Goal = learning.Goal,
            Minutes = learning.DailyMinutes,
            Accent = learning.Accent switch
            {
                "UK" => "Anh-Anh",
                "US" => "Anh-Mỹ",
                _ => saved.Accent,
            },
            Onboarded = true,
            Revision = learning.Rev,
        };
    }

    private static UseCaseException PreferenceConflict() =>
        new(
            409,
            "profile.concurrent_update",
            "Hồ sơ đã thay đổi. Hãy tải lại và lưu lần nữa."
        );

    public async Task CheckInAsync(Guid learner, CancellationToken ct)
    {
        await using var tx = await db.BeginLearnerUpdateAsync(learner, ct);
        var (row, state) = await LoadAsync(learner, ct);
        RequireOnboarded(state);
        state.CheckIns = state
            .CheckIns.Append(Day(clock.GetUtcNow()))
            .Distinct()
            .OrderDescending()
            .Take(366)
            .ToArray();
        Save(learner, row, state);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    internal async Task<(AcademicLearner? Row, StudyProfile Data)> LoadAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var row = await db.Set<AcademicLearner>().FindAsync([learner], ct);
        StudyProfile state;
        if (row is not null)
            state = Decode<StudyProfile>(row.Payload);
        else
        {
            var name = await db
                .AccountStates.Where(s => s.UserId == learner)
                .Select(s => s.DisplayName)
                .SingleOrDefaultAsync(ct);
            state = new(
                new(
                    name ?? "Học viên",
                    "A1",
                    "B1",
                    "Giao tiếp",
                    Certificates[^1],
                    "Anh-Mỹ",
                    15,
                    false,
                    false
                )
            );
        }
        if (
            !state.Preferences.Onboarded
            && await db.LearningProfiles.AnyAsync(
                profile => profile.UserId == learner,
                ct
            )
        )
            state = state with
            {
                Preferences = state.Preferences with { Onboarded = true },
            };
        return (row, state);
    }

    internal void Save(Guid learner, AcademicLearner? row, StudyProfile state)
    {
        var payload = Encode(state);
        if (row is null)
            db.Set<AcademicLearner>()
                .Add(new() { Id = learner, Payload = payload });
        else
            row.Payload = payload;
    }

    internal static void RequireOnboarded(StudyProfile profile)
    {
        if (!profile.Preferences.Onboarded)
            throw new UseCaseException(
                403,
                "academic.onboarding_required",
                "Hoàn tất thiết lập học tập trước khi bắt đầu."
            );
    }

    internal static AcademicLearner NewLearner(
        Guid id,
        string name,
        bool onboarded,
        ProficiencyLevel level = ProficiencyLevel.A1,
        int minutes = 15
    ) =>
        new()
        {
            Id = id,
            Payload = Encode(
                new StudyProfile(
                    new(
                        name,
                        level.ToString(),
                        Levels[
                            Math.Max(
                                2,
                                Math.Min((int)level + 1, Levels.Length - 1)
                            )
                        ],
                        "Giao tiếp",
                        Certificates[^1],
                        "Anh-Mỹ",
                        minutes,
                        false,
                        onboarded
                    )
                )
            ),
        };
}
