using System.Security.Cryptography;
using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Retention;

namespace EStudy.Application.Retention;

public sealed record DueVocabularyItem(Guid Id, Guid EntryId, string DisplayTerm, string Meaning,
    string? Ipa, int Stage, DateTimeOffset DueAt, Guid Revision);
public sealed record DueVocabularyPage(Guid AccountId, IReadOnlyList<DueVocabularyItem> Items, int Total, int Page, int PageSize);
public sealed record ReviewInput(string? Rating, string? RequestKey, Guid ExpectedRevision);
public sealed record ReviewResult(Guid Id, Guid LearnerVocabularyId, string Rating, bool WasDue,
    string PolicyVersion, int PreviousStage, DateTimeOffset PreviousDueAt,
    int NextStage, DateTimeOffset NextDueAt, DateTimeOffset ReviewedAt, bool DueXpEligible, Guid Revision);
public sealed record ReviewTarget(Guid Id, Guid Revision, ReviewSchedule Schedule, bool IsSuspended);
public sealed record RecordedReview(string PayloadHash, ReviewResult Result);

public interface IReviewQueries
{
    // One UTC cutoff for count and page; only this learner, unsuspended,
    // DueAt <= cutoff, ordered by DueAt then Id, with bounded paging.
    Task<DueVocabularyPage> DueAsync(Guid userId, DateTimeOffset cutoff, int page, int pageSize, CancellationToken ct);
}

public interface IReviewStore
{
    // No independent vocabulary bank: these ports adapt UC-10's LearnerVocabulary.
    Task<ReviewTarget?> FindOwnedAsync(Guid userId, Guid id, CancellationToken ct);
    Task<RecordedReview?> FindRecordedAsync(Guid userId, Guid id, string requestKey, CancellationToken ct);

    // Explicit transaction boundary invoked by the application. Compare the
    // owner's current revision and suspension state, update the existing
    // LearnerVocabulary, insert immutable log + key/hash in one transaction.
    // Return false only for known revision/key conflicts, after rollback and
    // clearing tracking; unexpected failures propagate. Unique (id, key)
    // is authoritative, with ordinal/case-sensitive key semantics.
    Task<bool> TryCommitReviewAsync(Guid userId, Guid id, Guid expectedRevision,
        string requestKey, string payloadHash, ReviewResult result, CancellationToken ct);
}

public sealed class ReviewUseCases(IReviewQueries queries, IReviewStore store,
    LearnerOnboarding onboarding, TimeProvider clock)
{
    public async Task<DueVocabularyPage> DueAsync(Actor actor, int page, int pageSize, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (page is < 1 or > 1000 || pageSize is < 1 or > 100)
            throw new UseCaseException(400, "review.invalid_page", "Page must be 1–1000 and page size 1–100.");
        return await queries.DueAsync(actor.Id, clock.GetUtcNow(), page, pageSize, ct);
    }

    public async Task<ReviewResult> ReviewAsync(Actor actor, Guid id, ReviewInput input, CancellationToken ct)
    {
        await onboarding.RequireCompletedAsync(actor, ct);
        if (input.Rating is null || !Enum.GetNames<RecallRating>().Contains(input.Rating, StringComparer.Ordinal)
            || !Enum.TryParse<RecallRating>(input.Rating, out var rating))
            throw new UseCaseException(400, "review.invalid_rating", "Rating must be Again, Hard, Good or Easy.");
        if (string.IsNullOrWhiteSpace(input.RequestKey) || input.RequestKey.Length > 64
            || input.RequestKey.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-' && c != '_'))
            throw new UseCaseException(400, "review.invalid_request_key", "Use 1–64 ASCII letters, digits, hyphens or underscores.");
        if (input.ExpectedRevision == Guid.Empty)
            throw new UseCaseException(400, "review.invalid_revision", "Expected revision is required.");

        var key = input.RequestKey;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            $"{id:D}|{rating}|{input.ExpectedRevision:D}"))).ToLowerInvariant();

        var target = await store.FindOwnedAsync(actor.Id, id, ct)
            ?? throw new UseCaseException(404, "review.not_found", "Vocabulary item not found.");
        var recorded = await store.FindRecordedAsync(actor.Id, id, key, ct);
        if (recorded is not null)
            return Replay(recorded, hash);
        if (target.IsSuspended)
            throw new UseCaseException(409, "review.suspended", "Vocabulary item is suspended.");
        if (target.Revision != input.ExpectedRevision)
        {
            // The winner may have committed between loading the target and
            // reading its log. Same-key replay must win over stale revision.
            recorded = await store.FindRecordedAsync(actor.Id, id, key, ct);
            if (recorded is not null)
                return Replay(recorded, hash);
            throw Conflict();
        }

        var transition = target.Schedule.Review(rating, clock.GetUtcNow());
        var result = new ReviewResult(Guid.NewGuid(), id, rating.ToString(), transition.WasDue,
            transition.PolicyVersion, transition.Previous.Stage, transition.Previous.DueAt,
            transition.Next.Stage, transition.Next.DueAt, transition.ReviewedAt,
            transition.DueXpEligible, Guid.NewGuid());
        if (await store.TryCommitReviewAsync(actor.Id, id, target.Revision, key, hash, result, ct))
            return result;

        recorded = await store.FindRecordedAsync(actor.Id, id, key, ct);
        if (recorded is not null)
            return Replay(recorded, hash);
        throw Conflict();
    }

    private static ReviewResult Replay(RecordedReview recorded, string hash) =>
        recorded.PayloadHash == hash ? recorded.Result :
            throw new UseCaseException(409, "review.conflicting_request", "Request key was used with a different payload.");

    private static UseCaseException Conflict() =>
        new(409, "review.concurrent_update", "Vocabulary item changed. Reload before rating again.");
}
