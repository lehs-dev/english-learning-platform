using EStudy.Application.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.SelfStudy.Profiles;

public static class LearnerStudyProfilePolicy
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

    public static void Validate(StudyPreferences request)
    {
        if (
            !Levels.Contains(request.Level)
            || !Levels.Contains(request.TargetLevel)
            || Array.IndexOf(Levels, request.TargetLevel)
                < Array.IndexOf(Levels, request.Level)
            || !Certificates.Contains(request.Certificate)
            || request.Accent is not ("Anh-Anh" or "Anh-Mỹ")
            || request.Name?.Trim().Length is not (>= 2 and <= 40)
            || request.Name.Any(char.IsControl)
        )
            throw SelfStudyErrors.Invalid("Lựa chọn hồ sơ chưa hợp lệ.");
    }

    public static StudyPreferences DashboardPreferences(
        StudyPreferences saved,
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

    public static LearnerStudyProfile CreateDefault(
        string name,
        bool onboarded,
        ProficiencyLevel level = ProficiencyLevel.A1,
        int minutes = 15
    ) =>
        new(
            new(
                name,
                level.ToString(),
                Levels[
                    Math.Max(2, Math.Min((int)level + 1, Levels.Length - 1))
                ],
                "Giao tiếp",
                Certificates[^1],
                "Anh-Mỹ",
                minutes,
                false,
                onboarded
            )
        );

    public static void RequireOnboarded(LearnerStudyProfile profile)
    {
        if (!profile.Preferences.Onboarded)
            throw new UseCaseException(
                403,
                "academic.onboarding_required",
                "Hoàn tất thiết lập học tập trước khi bắt đầu."
            );
    }

    public static UseCaseException PreferenceConflict() =>
        new(
            409,
            "profile.concurrent_update",
            "Hồ sơ đã thay đổi. Hãy tải lại và lưu lần nữa."
        );
}
