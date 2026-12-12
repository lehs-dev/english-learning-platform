using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Domain.Retention;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.SelfStudy.Persistence.StudySessionStorage;

namespace EStudy.Infrastructure.Development;

internal sealed class LegacyVocabularyBankImport(
    StudyDbContext db,
    IVocabularyWordSource vocabulary,
    ILearnerStudyProfileStore profiles
)
{
    internal async Task ImportAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync(
            """
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'EStudy:AcademicVocabularyMigration', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not lock Academic vocabulary migration.', 1;
            """,
            ct
        );
        var words = (await vocabulary.WordsAsync(ct))
            .Where(word => word.EntryId.HasValue)
            .ToDictionary(word => word.Id, word => word.EntryId!.Value);
        var candidates = await db.Set<LearnerStudyProfileRow>()
            .Where(row =>
                row.Payload.Contains("\"bank\":")
                && !row.Payload.Contains("\"bank\":{},")
            )
            .OrderBy(row => row.Id)
            .ToArrayAsync(ct);
        foreach (var row in candidates)
        {
            var profile = Decode<LearnerStudyProfile>(row.Payload);
            var legacy = profile
                .Bank.Where(pair => words.ContainsKey(pair.Key))
                .ToArray();
            if (legacy.Length == 0)
                continue;
            var entryIds = legacy.Select(pair => words[pair.Key]).ToArray();
            var cards = await db.Set<LearnerVocabulary>()
                .Where(card =>
                    card.UserId == row.Id && entryIds.Contains(card.EntryId)
                )
                .ToDictionaryAsync(card => card.EntryId, ct);
            var entries = await db.Set<VocabularyEntry>()
                .AsNoTracking()
                .Where(entry =>
                    entryIds.Contains(entry.Id) && entry.RetiredAt == null
                )
                .ToDictionaryAsync(entry => entry.Id, ct);
            var payloads = await db.Set<SelfStudySessionRow>()
                .AsNoTracking()
                .Where(session =>
                    session.LearnerId == row.Id
                    && session.Payload.Contains("\"mode\":\"review\"")
                )
                .Select(session => session.Payload)
                .ToArrayAsync(ct);
            var reviews = payloads
                .Select(Decode<SelfStudySession>)
                .SelectMany(session => session.Answers)
                .GroupBy(answer => answer.Key, StringComparer.Ordinal)
                .ToDictionary(
                    group => group.Key,
                    group =>
                        group.Max(answer =>
                            (DateTimeOffset?)answer.Value.AnsweredAt
                        ),
                    StringComparer.Ordinal
                );
            foreach (var pair in legacy)
            {
                if (!entries.TryGetValue(words[pair.Key], out var entry))
                    continue;
                var reviewedAt = reviews.GetValueOrDefault(pair.Key);
                if (!cards.TryGetValue(entry.Id, out var card))
                {
                    card = LearnerVocabulary.Add(
                        Guid.NewGuid(),
                        row.Id,
                        entry,
                        Guid.NewGuid(),
                        reviewedAt ?? pair.Value.DueAt
                    );
                    db.Set<LearnerVocabulary>().Add(card);
                    card.ImportSchedule(
                        new(pair.Value.Stage, pair.Value.DueAt),
                        reviewedAt,
                        Guid.NewGuid()
                    );
                }
                else if (
                    !card.IsSuspended
                    && (
                        reviewedAt.HasValue
                            && (
                                !card.LastReviewedAt.HasValue
                                || reviewedAt > card.LastReviewedAt
                            )
                        || !reviewedAt.HasValue
                            && !card.LastReviewedAt.HasValue
                            && pair.Value.DueAt < card.AddedAt
                    )
                )
                    card.ImportSchedule(
                        new(pair.Value.Stage, pair.Value.DueAt),
                        reviewedAt,
                        Guid.NewGuid()
                    );
                profile.Bank.Remove(pair.Key);
            }
            profile.BankMigrated = true;
            await profiles.StageAsync(row.Id, profile, ct);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
