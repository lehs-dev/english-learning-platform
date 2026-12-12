using EStudy.Application.Content.QuestionBank;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.QuestionBank;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Content.QuestionBank;

internal sealed class SqlQuestionBankStore(StudyDbContext db)
    : IQuestionBankPersistence,
        IQuizQuestionSource
{
    public async Task<QuestionBankEntry?> FindOwnedAsync(
        Guid teacherId,
        Guid questionId,
        CancellationToken ct
    )
    {
        var row = await db.Set<QuestionBankRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(
                row => row.Id == questionId && row.TeacherId == teacherId,
                ct
            );
        return row is null ? null : QuestionBankRowMapper.ToEntry(row);
    }

    public async Task<
        IReadOnlyDictionary<Guid, QuestionBankEntry>
    > FindActiveOwnedAsync(
        Guid teacherId,
        Guid[] questionIds,
        CancellationToken ct
    )
    {
        var rows = await db.Set<QuestionBankRow>()
            .AsNoTracking()
            .Where(row =>
                row.TeacherId == teacherId
                && row.ArchivedAt == null
                && questionIds.Contains(row.Id)
            )
            .ToArrayAsync(ct);
        return rows.ToDictionary(row => row.Id, QuestionBankRowMapper.ToEntry);
    }

    public async Task<bool> TrySaveAsync(
        QuestionBankEntry entry,
        Guid? expectedRevision,
        CancellationToken ct
    )
    {
        QuestionBankRow row;
        if (expectedRevision is null)
        {
            row = new() { Id = entry.Id, TeacherId = entry.TeacherId };
            db.Add(row);
        }
        else
        {
            var existing = await db.Set<QuestionBankRow>()
                .SingleOrDefaultAsync(
                    row =>
                        row.Id == entry.Id && row.TeacherId == entry.TeacherId,
                    ct
                );
            if (existing is null || existing.Revision != expectedRevision)
                return false;
            row = existing;
        }
        QuestionBankRowMapper.Apply(entry, row);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
