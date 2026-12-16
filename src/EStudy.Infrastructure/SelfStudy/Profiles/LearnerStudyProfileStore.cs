using EStudy.Application.Common;
using EStudy.Application.Engagement;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Domain.Content;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.Persistence.Transactions;
using EStudy.Infrastructure.SelfStudy.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.SelfStudy.Profiles;

public sealed class LearnerStudyProfileStore(
    StudyDbContext db,
    IStudyPreferenceCommit studyPreferences
) : ILearnerStudyProfileStore, ILearnerStudyPreferencePersistence
{
    public async Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await db.BeginLearnerUpdateAsync(learnerId, ct)
        );

    public async Task<LearnerStudyProfile> LoadAsync(
        Guid learnerId,
        CancellationToken ct
    ) => (await LoadRowAsync(learnerId, ct)).Data;

    internal async Task<(
        LearnerStudyProfileRow? Row,
        LearnerStudyProfile Data
    )> LoadRowAsync(Guid learnerId, CancellationToken ct)
    {
        var row = await db.Set<LearnerStudyProfileRow>()
            .FindAsync([learnerId], ct);
        LearnerStudyProfile profile;
        if (row is not null)
            profile = Decode<LearnerStudyProfile>(row.Payload);
        else
        {
            var name = await db
                .AccountStates.Where(account => account.UserId == learnerId)
                .Select(account => account.DisplayName)
                .SingleOrDefaultAsync(ct);
            profile = LearnerStudyProfilePolicy.CreateDefault(
                name ?? "Học viên",
                false
            );
        }
        if (
            !profile.Preferences.Onboarded
            && await db.LearningProfiles.AnyAsync(
                learning => learning.UserId == learnerId,
                ct
            )
        )
            profile = profile with
            {
                Preferences = profile.Preferences with { Onboarded = true },
            };
        return (row, profile);
    }

    public async Task StageAsync(
        Guid learnerId,
        LearnerStudyProfile profile,
        CancellationToken ct
    )
    {
        var row = await db.Set<LearnerStudyProfileRow>()
            .FindAsync([learnerId], ct);
        Save(learnerId, row, profile);
    }

    internal void Save(
        Guid learnerId,
        LearnerStudyProfileRow? row,
        LearnerStudyProfile profile
    )
    {
        var payload = Encode(profile);
        if (row is null)
            db.Set<LearnerStudyProfileRow>()
                .Add(new() { Id = learnerId, Payload = payload });
        else
            row.Payload = payload;
    }

    public async Task UpdateDisplayNameAsync(
        Guid learnerId,
        string displayName,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var account = await db.AccountStates.FindAsync([learnerId], ct);
        if (account is not null && account.DisplayName != displayName)
            account.ChangeAcademicDisplayName(displayName, now);
    }

    public async Task<bool> TrySavePreferencesAsync(
        Guid learnerId,
        DateTimeOffset now,
        bool minutesChanged,
        bool creatingLearningProfile,
        CancellationToken ct
    )
    {
        try
        {
            if (minutesChanged)
                await studyPreferences.CommitAsync(learnerId, now, ct);
            else
                await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException error)
            when (creatingLearningProfile
                && error.InnerException is SqlException { Number: 2601 or 2627 }
            )
        {
            return false;
        }
    }

    public async Task SaveAttendanceAsync(CancellationToken ct) =>
        await db.SaveChangesAsync(ct);

    internal static LearnerStudyProfileRow NewLearner(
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
                LearnerStudyProfilePolicy.CreateDefault(
                    name,
                    onboarded,
                    level,
                    minutes
                )
            ),
        };
}
