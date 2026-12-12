using EStudy.Domain.Common;

namespace EStudy.Domain.Retention;

// UC-10 creates this aggregate; UC-11 owns review transitions and logs.
public sealed class LearnerVocabulary
{
    public const string InitialPolicyVersion = ReviewSchedule.PolicyVersion;

    private LearnerVocabulary() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid EntryId { get; private set; }
    public int Stage { get; private set; }
    public DateTimeOffset DueAt { get; private set; }
    public DateTimeOffset AddedAt { get; private set; }
    public DateTimeOffset? LastReviewedAt { get; private set; }
    public bool IsSuspended { get; private set; }
    public string PolicyVersion { get; private set; } = null!;
    public Guid Revision { get; private set; }

    public static LearnerVocabulary Add(
        Guid id,
        Guid userId,
        VocabularyEntry entry,
        Guid revision,
        DateTimeOffset now
    )
    {
        if (id == Guid.Empty || userId == Guid.Empty || revision == Guid.Empty)
            throw new DomainException(
                "retention.invalid_identity",
                "Vocabulary identity, owner and revision are required."
            );
        if (entry.RetiredAt is not null)
            throw new DomainException(
                "retention.entry_unavailable",
                "Vocabulary entry is unavailable."
            );
        var schedule = ReviewSchedule.NewlyAdded(now);
        return new LearnerVocabulary
        {
            Id = id,
            UserId = userId,
            EntryId = entry.Id,
            Stage = schedule.Stage,
            DueAt = schedule.DueAt,
            AddedAt = schedule.DueAt,
            PolicyVersion = InitialPolicyVersion,
            Revision = revision,
        };
    }

    public ReviewTransition RecordReview(
        RecallRating rating,
        DateTimeOffset now,
        Guid revision
    )
    {
        if (IsSuspended)
            throw new DomainException(
                "review.suspended",
                "Vocabulary item is suspended."
            );
        RequireRevision(revision);
        var transition = new ReviewSchedule(Stage, DueAt).Review(rating, now);
        Stage = transition.Next.Stage;
        DueAt = transition.Next.DueAt;
        LastReviewedAt = transition.ReviewedAt;
        PolicyVersion = transition.PolicyVersion;
        Revision = revision;
        return transition;
    }

    public void ImportSchedule(
        ReviewSchedule schedule,
        DateTimeOffset? lastReviewedAt,
        Guid revision
    )
    {
        RequireRevision(revision);
        Stage = schedule.Stage;
        DueAt = schedule.DueAt;
        LastReviewedAt = lastReviewedAt?.ToUniversalTime();
        PolicyVersion = ReviewSchedule.PolicyVersion;
        Revision = revision;
    }

    public void SetSuspended(bool suspended, Guid revision)
    {
        RequireRevision(revision);
        IsSuspended = suspended;
        Revision = revision;
    }

    private void RequireRevision(Guid revision)
    {
        if (revision == Guid.Empty || revision == Revision)
            throw new DomainException(
                "review.invalid_revision",
                "A new revision is required."
            );
    }
}
