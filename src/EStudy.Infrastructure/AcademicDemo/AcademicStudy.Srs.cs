using EStudy.Application.Common;
using EStudy.Domain.Retention;
using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStudy
{
    private async Task<(Word Word, LearnerVocabulary Card)[]> SavedBankAsync(Guid learner, Word[] words, CancellationToken ct)
    {
        var byEntry = words.Where(word => word.EntryId.HasValue).ToDictionary(word => word.EntryId!.Value);
        var cards = await db.Set<LearnerVocabulary>().AsNoTracking().Where(card => card.UserId == learner &&
            !card.IsSuspended).OrderBy(card => card.AddedAt).ThenBy(card => card.Id).ToArrayAsync(ct);
        return cards.Where(card => byEntry.ContainsKey(card.EntryId)).Select(card => (byEntry[card.EntryId], card)).ToArray();
    }

    private async Task UpdateBankAsync(Guid learner, Word[] catalogue, Word[] selected, DateTimeOffset now, CancellationToken ct)
    {
        var visible = catalogue.Where(word => word.EntryId.HasValue).Select(word => word.EntryId!.Value).ToHashSet();
        var wanted = selected.Where(word => word.EntryId.HasValue).Select(word => word.EntryId!.Value).ToHashSet();
        var cards = await db.Set<LearnerVocabulary>().Where(card => card.UserId == learner).ToArrayAsync(ct);
        var existing = cards.Where(card => visible.Contains(card.EntryId)).ToDictionary(card => card.EntryId);
        foreach (var card in existing.Values)
        {
            var suspend = !wanted.Contains(card.EntryId);
            if (card.IsSuspended != suspend)
                card.SetSuspended(suspend, Guid.NewGuid());
        }
        var missing = wanted.Except(existing.Keys).ToArray();
        if (missing.Length == 0)
            return;
        var entries = await db.Set<VocabularyEntry>().AsNoTracking().Where(entry => missing.Contains(entry.Id) && entry.RetiredAt == null)
            .ToArrayAsync(ct);
        if (entries.Length != missing.Length)
            throw BankConflict();
        foreach (var entry in entries)
            db.Set<LearnerVocabulary>().Add(LearnerVocabulary.Add(Guid.NewGuid(), learner, entry, Guid.NewGuid(), now));
    }

    internal async Task MigrateStudyBanksAsync(CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource = N'EStudy:AcademicVocabularyMigration', @LockMode = N'Exclusive',
                @LockOwner = N'Transaction', @LockTimeout = 15000;
            IF @result < 0 THROW 51000, 'Could not lock Academic vocabulary migration.', 1;
            """, ct);
        var words = (await vocabulary.WordsAsync(ct)).Where(word => word.EntryId.HasValue)
            .ToDictionary(word => word.Id, word => word.EntryId!.Value);
        var candidates = await db.Set<AcademicLearner>().Where(row => row.Payload.Contains("\"bank\":") &&
            !row.Payload.Contains("\"bank\":{},")).OrderBy(row => row.Id).ToArrayAsync(ct);
        foreach (var row in candidates)
        {
            var profile = Decode<Profile>(row.Payload);
            var legacy = profile.Bank.Where(pair => words.ContainsKey(pair.Key)).ToArray();
            if (legacy.Length == 0)
                continue;
            var entryIds = legacy.Select(pair => words[pair.Key]).ToArray();
            var cards = await db.Set<LearnerVocabulary>().Where(card => card.UserId == row.Id && entryIds.Contains(card.EntryId))
                .ToDictionaryAsync(card => card.EntryId, ct);
            var entries = await db.Set<VocabularyEntry>().AsNoTracking().Where(entry => entryIds.Contains(entry.Id) && entry.RetiredAt == null)
                .ToDictionaryAsync(entry => entry.Id, ct);
            var payloads = await db.Set<AcademicSession>().AsNoTracking().Where(session => session.LearnerId == row.Id &&
                session.Payload.Contains("\"mode\":\"review\"")).Select(session => session.Payload).ToArrayAsync(ct);
            var reviews = payloads.Select(Decode<State>).SelectMany(session => session.Answers)
                .GroupBy(answer => answer.Key, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Max(answer => (DateTimeOffset?)answer.Value.AnsweredAt), StringComparer.Ordinal);
            foreach (var pair in legacy)
            {
                if (!entries.TryGetValue(words[pair.Key], out var entry))
                    continue;
                var reviewedAt = reviews.GetValueOrDefault(pair.Key);
                if (!cards.TryGetValue(entry.Id, out var card))
                {
                    card = LearnerVocabulary.Add(Guid.NewGuid(), row.Id, entry, Guid.NewGuid(), reviewedAt ?? pair.Value.DueAt);
                    db.Set<LearnerVocabulary>().Add(card);
                    card.ImportSchedule(new(pair.Value.Stage, pair.Value.DueAt), reviewedAt, Guid.NewGuid());
                }
                else if (!card.IsSuspended && (reviewedAt.HasValue && (!card.LastReviewedAt.HasValue || reviewedAt > card.LastReviewedAt) ||
                    !reviewedAt.HasValue && !card.LastReviewedAt.HasValue && pair.Value.DueAt < card.AddedAt))
                    card.ImportSchedule(new(pair.Value.Stage, pair.Value.DueAt), reviewedAt, Guid.NewGuid());
                profile.Bank.Remove(pair.Key);
            }
            profile.BankMigrated = true;
            Save(row.Id, row, profile);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static UseCaseException BankConflict() =>
        new(409, "retention.bank_changed", "Kho từ vừa thay đổi. Hãy tải lại để tiếp tục.");
}
