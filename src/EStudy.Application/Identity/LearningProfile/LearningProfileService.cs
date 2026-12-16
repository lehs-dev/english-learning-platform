using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Domain.Common;
using EStudy.Domain.Content;
using EStudy.Domain.Learning;

namespace EStudy.Application.Identity;

public sealed class LearningProfileService(
    ILearningProfileRepository repository,
    LearnerOnboardingService onboarding,
    ITimeZoneCatalogue timeZones,
    IUnitOfWork unitOfWork,
    TimeProvider clock,
    IStudyPreferenceCommit preferences
)
{
    public async Task<ProfileOptions> OptionsAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        return new(
            Enum.GetNames<ProficiencyLevel>(),
            ["US", "UK"],
            timeZones.Ids,
            false
        );
    }

    public async Task<ProfileView> GetAsync(Actor actor, CancellationToken ct)
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        var profile = await repository.FindAsync(actor.Id, ct);
        return new(actor.Id, profile is null ? null : ToDto(profile));
    }

    public async Task<ProfileView> SaveAsync(
        Actor actor,
        LearningProfileInput input,
        CancellationToken ct
    )
    {
        await onboarding.RequireEligibleAsync(actor, ct);
        // Account ID is a precondition only, never the source of resource ownership.
        // It prevents a stale tab from posting A's settings using B's newly acquired cookie/CSRF.
        if (input.ExpectedAccountId != actor.Id)
            throw new UseCaseException(
                409,
                "profile.account_changed",
                "Account changed. Reload before saving."
            );
        if (
            input.Level is null
            || !Enum.GetNames<ProficiencyLevel>()
                .Contains(input.Level, StringComparer.Ordinal)
            || !Enum.TryParse<ProficiencyLevel>(input.Level, out var level)
        )
            throw new UseCaseException(
                400,
                "profile.invalid_level",
                "Choose A1–C2."
            );
        if (!timeZones.IsValid(input.TimeZoneId))
            throw new UseCaseException(
                400,
                "profile.invalid_timezone",
                "Choose a valid IANA timezone."
            );

        var profile = await repository.FindAsync(actor.Id, ct);
        if (profile?.Rev != input.Revision)
            throw new UseCaseException(
                409,
                "profile.concurrent_update",
                "Reload profile before saving."
            );
        var now = clock.GetUtcNow();
        var studyPreferencesChanged =
            profile is not null
            && (
                profile.TimeZoneId != input.TimeZoneId
                || profile.DailyMinutes != input.DailyMinutes
            );
        try
        {
            if (profile is null)
            {
                profile = LearningProfile.Create(
                    actor.Id,
                    level,
                    input.Goal,
                    input.Accent,
                    input.DailyMinutes,
                    input.TimeZoneId,
                    input.LeaderboardDisplayMode,
                    input.LeaderboardDisplayName,
                    Guid.NewGuid(),
                    now
                );
                repository.Add(profile);
            }
            else
                profile.ChangePreferences(
                    level,
                    input.Goal,
                    input.Accent,
                    input.DailyMinutes,
                    input.TimeZoneId,
                    input.LeaderboardDisplayMode,
                    input.LeaderboardDisplayName,
                    Guid.NewGuid(),
                    now
                );
        }
        catch (DomainException ex)
        {
            throw new UseCaseException(400, ex.Code, ex.Message);
        }

        if (studyPreferencesChanged)
            await preferences.CommitAsync(actor.Id, now, ct);
        else
            await unitOfWork.CommitAsync(ct);
        return new(actor.Id, ToDto(profile));
    }

    private static LearningProfileDto ToDto(LearningProfile p) =>
        new(
            p.Level.ToString(),
            p.Goal,
            p.Accent,
            p.DailyMinutes,
            p.TimeZoneId,
            p.LeaderboardDisplayMode,
            p.LeaderboardDisplayName,
            p.Rev,
            p.UpdatedAt
        );
}
