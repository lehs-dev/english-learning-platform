using EStudy.Application.Common;
using EStudy.Application.Retention;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Retention;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class VocabularyStore(StudyDbContext db)
    : IVocabularyRepository,
        IVocabularyQueries,
        IVocabularyUnitOfWork
{
    public Task<VocabularyEntry?> FindEntryAsync(
        Guid entryId,
        CancellationToken ct
    ) =>
        AuthoredVocabulary
            .Available(db)
            .SingleOrDefaultAsync(
                e => e.Id == entryId && e.RetiredAt == null,
                ct
            );

    public Task<LearnerVocabulary?> FindAsync(
        Guid userId,
        Guid entryId,
        CancellationToken ct
    ) =>
        db.Set<LearnerVocabulary>()
            .SingleOrDefaultAsync(
                x => x.UserId == userId && x.EntryId == entryId,
                ct
            );

    public void Add(LearnerVocabulary item) =>
        db.Set<LearnerVocabulary>().Add(item);

    public async Task<IReadOnlyList<VocabularyEntryDto>> EntriesAsync(
        string? languageCode,
        string? normalizedPrefix,
        int skip,
        int take,
        CancellationToken ct
    )
    {
        var query = AuthoredVocabulary
            .Available(db)
            .Where(e => e.RetiredAt == null);
        if (languageCode is not null)
            query = query.Where(e => e.LanguageCode == languageCode);
        if (normalizedPrefix is not null)
            query = query.Where(e =>
                e.NormalizedTerm.StartsWith(normalizedPrefix)
            );
        var rows = await query
            .OrderBy(e => e.NormalizedTerm)
            .ThenBy(e => e.LanguageCode)
            .ThenBy(e => e.SenseKey)
            .ThenBy(e => e.Id)
            .Skip(skip)
            .Take(take)
            .ToListAsync(ct);
        return rows.Select(VocabularyUseCases.ToDto).ToArray();
    }

    public async Task<IReadOnlyList<BankItemDto>> BankAsync(
        Guid userId,
        int skip,
        int take,
        CancellationToken ct
    )
    {
        var available = AuthoredVocabulary.Available(db);
        var rows = await db.Set<LearnerVocabulary>()
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId
                && !x.IsSuspended
                && available.Any(entry => entry.Id == x.EntryId)
            )
            .OrderByDescending(x => x.AddedAt)
            .ThenBy(x => x.Id)
            .Skip(skip)
            .Take(take)
            .Join(
                db.Set<VocabularyEntry>().AsNoTracking(),
                item => item.EntryId,
                entry => entry.Id,
                (item, entry) => new { Item = item, Entry = entry }
            )
            .OrderByDescending(x => x.Item.AddedAt)
            .ThenBy(x => x.Item.Id)
            .ToListAsync(ct);
        return rows.Select(x => new BankItemDto(
                VocabularyUseCases.ToDto(x.Item),
                x.Entry.RetiredAt is null
                    ? VocabularyUseCases.ToDto(x.Entry)
                    : null
            ))
            .ToArray();
    }

    public async Task CommitAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            throw new UseCaseException(
                409,
                "retention.bank_changed",
                "The saved vocabulary changed. Refresh and retry."
            );
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql
                && sql.Number is 2601 or 2627
                && sql.Message.Contains(
                    "UX_LearnerVocabulary_UserId_EntryId",
                    StringComparison.Ordinal
                )
            )
        {
            db.ChangeTracker.Clear();
            throw new UseCaseException(
                409,
                "retention.already_added",
                "Vocabulary entry was already added."
            );
        }
    }
}
