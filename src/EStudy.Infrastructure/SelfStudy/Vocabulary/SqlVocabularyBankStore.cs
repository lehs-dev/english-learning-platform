using EStudy.Application.Common;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Transactions;
using EStudy.Infrastructure.SelfStudy.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.SelfStudy.Vocabulary;

internal sealed class SqlVocabularyBankStore(StudyDbContext db)
    : IVocabularyBankPersistence
{
    public async Task<IApplicationTransaction> BeginAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        new SqlApplicationTransaction(
            await db.BeginLearnerUpdateAsync(learnerId, ct)
        );

    public Task<LearnerVocabulary[]> ReadSavedCardsAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db.Set<LearnerVocabulary>()
            .AsNoTracking()
            .Where(card => card.UserId == learnerId && !card.IsSuspended)
            .OrderBy(card => card.AddedAt)
            .ThenBy(card => card.Id)
            .ToArrayAsync(ct);

    public Task<LearnerVocabulary[]> ReadCardsForUpdateAsync(
        Guid learnerId,
        CancellationToken ct
    ) =>
        db.Set<LearnerVocabulary>()
            .Where(card => card.UserId == learnerId)
            .ToArrayAsync(ct);

    public Task<VocabularyEntry[]> ReadActiveEntriesAsync(
        Guid[] entryIds,
        CancellationToken ct
    ) =>
        db.Set<VocabularyEntry>()
            .AsNoTracking()
            .Where(entry =>
                entryIds.Contains(entry.Id) && entry.RetiredAt == null
            )
            .ToArrayAsync(ct);

    public void Add(LearnerVocabulary card) =>
        db.Set<LearnerVocabulary>().Add(card);

    public async Task<bool> TrySaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is SqlException { Number: 2601 or 2627 } sql
                && sql.Message.Contains(
                    "UX_LearnerVocabulary_UserId_EntryId",
                    StringComparison.Ordinal
                )
            )
        {
            return false;
        }
    }
}
