using EStudy.Application.Retention;
using EStudy.Domain.Engagement;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Retention;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal sealed class ReviewStore(StudyDbContext db, StudyDayStore studyDays)
    : IReviewStore,
        IReviewQueries
{
    public async Task<DueVocabularyPage> DueAsync(
        Guid userId,
        DateTimeOffset cutoff,
        int page,
        int pageSize,
        CancellationToken ct
    )
    {
        var due = db.Set<LearnerVocabulary>()
            .AsNoTracking()
            .Where(x =>
                x.UserId == userId && !x.IsSuspended && x.DueAt <= cutoff
            )
            .Join(
                AuthoredVocabulary
                    .Available(db)
                    .Where(e => e.RetiredAt == null),
                item => item.EntryId,
                entry => entry.Id,
                (item, entry) => new { Item = item, Entry = entry }
            );
        var total = await due.CountAsync(ct);
        var items = await due.OrderBy(x => x.Item.DueAt)
            .ThenBy(x => x.Item.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(x => new DueVocabularyItem(
                x.Item.Id,
                x.Item.EntryId,
                x.Entry.DisplayTerm,
                x.Entry.Meaning,
                x.Entry.Ipa,
                x.Item.Stage,
                x.Item.DueAt,
                x.Item.Revision
            ))
            .ToListAsync(ct);
        return new(userId, items, total, page, pageSize);
    }

    public async Task<ReviewTarget?> FindOwnedAsync(
        Guid userId,
        Guid id,
        CancellationToken ct
    )
    {
        var row = await db.Set<LearnerVocabulary>()
            .AsNoTracking()
            .Where(x => x.Id == id && x.UserId == userId)
            .Join(
                db.Set<VocabularyEntry>().AsNoTracking(),
                x => x.EntryId,
                e => e.Id,
                (item, entry) =>
                    new { Item = item, Retired = entry.RetiredAt != null }
            )
            .SingleOrDefaultAsync(ct);
        return row is null
            ? null
            : new(
                row.Item.Id,
                row.Item.Revision,
                new ReviewSchedule(row.Item.Stage, row.Item.DueAt),
                row.Item.IsSuspended || row.Retired
            );
    }

    public async Task<RecordedReview?> FindRecordedAsync(
        Guid userId,
        Guid id,
        string requestKey,
        CancellationToken ct
    )
    {
        var log = await db.Set<ReviewLog>()
            .AsNoTracking()
            .Where(x =>
                x.LearnerVocabularyId == id && x.RequestKey == requestKey
            )
            .Join(
                db.Set<LearnerVocabulary>()
                    .AsNoTracking()
                    .Where(x => x.UserId == userId),
                log => log.LearnerVocabularyId,
                item => item.Id,
                (log, _) => log
            )
            .SingleOrDefaultAsync(ct);
        return log is null ? null : new(log.PayloadHash, log.ToResult());
    }

    public async Task<bool> TryCommitReviewAsync(
        Guid userId,
        Guid id,
        Guid expectedRevision,
        string requestKey,
        string payloadHash,
        ReviewResult result,
        CancellationToken ct
    )
    {
        await using var transaction = db.Database.CurrentTransaction is null
            ? await studyDays.BeginAsync(userId, ct)
            : null;
        if (transaction is null)
            await studyDays.AcquireAsync(userId, ct);
        var item = await db.Set<LearnerVocabulary>()
            .SingleOrDefaultAsync(
                x =>
                    x.Id == id
                    && x.UserId == userId
                    && x.Revision == expectedRevision
                    && !x.IsSuspended
                    && db.Set<VocabularyEntry>()
                        .Any(e => e.Id == x.EntryId && e.RetiredAt == null),
                ct
            );
        if (item is null)
            return false;

        // Domain owns the transition. The application calculated the result
        // from the same revision; verify it matches before persisting.
        var rating = Enum.Parse<RecallRating>(result.Rating);
        var transition = item.RecordReview(
            rating,
            result.ReviewedAt,
            result.Revision
        );
        if (
            result.LearnerVocabularyId != id
            || transition.Previous.Stage != result.PreviousStage
            || transition.Previous.DueAt != result.PreviousDueAt
            || transition.Next.Stage != result.NextStage
            || transition.Next.DueAt != result.NextDueAt
            || transition.WasDue != result.WasDue
            || transition.PolicyVersion != result.PolicyVersion
            || transition.DueXpEligible != result.DueXpEligible
        )
            throw new InvalidOperationException(
                "Review result does not match the aggregate transition."
            );
        db.Set<ReviewLog>()
            .Add(
                new ReviewLog(result, requestKey, payloadHash, expectedRevision)
            );
        if (
            XpGrant.Review(
                result.Id,
                transition.Previous.DueAt,
                transition.ReviewedAt,
                rating
            ) is
            { } grant
        )
        {
            db.Set<XpLedgerEntry>()
                .Add(new(userId, grant, result.Id, transition.ReviewedAt));
            var day = await studyDays.StageDayAsync(
                userId,
                transition.ReviewedAt,
                ct
            );
            day.QualifyFromDueReview(result.Id, transition.ReviewedAt);
        }
        try
        {
            // Schedule, review log, qualification and XP commit together.
            await db.SaveChangesAsync(ct);
            if (transaction is not null)
                await transaction.CommitAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
        catch (DbUpdateException ex)
            when (ex.InnerException is SqlException sql
                && sql.Number is 2601 or 2627
                && sql.Message.Contains(
                    "UX_ReviewLogs_Item_RequestKey",
                    StringComparison.Ordinal
                )
            )
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
