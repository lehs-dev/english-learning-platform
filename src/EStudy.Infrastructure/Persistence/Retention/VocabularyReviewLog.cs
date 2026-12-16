using EStudy.Application.Retention;

namespace EStudy.Infrastructure.Persistence;

// Append-only stored answer. Keep the resulting revision for exact replay
// even after a later review changes LearnerVocabulary.Rev.
internal sealed class VocabularyReviewLog
{
    private VocabularyReviewLog() { }

    internal VocabularyReviewLog(
        ReviewResult result,
        string requestKey,
        string payloadHash,
        Guid previousRevision
    )
    {
        Id = result.Id;
        LearnerVocabularyId = result.LearnerVocabularyId;
        RequestKey = requestKey;
        PayloadHash = payloadHash;
        Rating = result.Rating;
        WasDue = result.WasDue;
        PolicyVersion = result.PolicyVersion;
        PreviousStage = result.PreviousStage;
        PreviousDueAt = result.PreviousDueAt;
        NextStage = result.NextStage;
        NextDueAt = result.NextDueAt;
        ReviewedAt = result.ReviewedAt;
        Revision = result.Revision;
        PreviousRevision = previousRevision;
    }

    public Guid Id { get; private set; }
    public Guid LearnerVocabularyId { get; private set; }
    public string RequestKey { get; private set; } = null!;
    public string PayloadHash { get; private set; } = null!;
    public string Rating { get; private set; } = null!;
    public bool WasDue { get; private set; }
    public string PolicyVersion { get; private set; } = null!;
    public int PreviousStage { get; private set; }
    public DateTimeOffset PreviousDueAt { get; private set; }
    public int NextStage { get; private set; }
    public DateTimeOffset NextDueAt { get; private set; }
    public DateTimeOffset ReviewedAt { get; private set; }
    public Guid Revision { get; private set; }

    // Unknown for legacy reviews; never infer provenance from timestamps.
    public Guid? PreviousRevision { get; private set; }

    public ReviewResult ToResult() =>
        new(
            Id,
            LearnerVocabularyId,
            Rating,
            WasDue,
            PolicyVersion,
            PreviousStage,
            PreviousDueAt,
            NextStage,
            NextDueAt,
            ReviewedAt,
            WasDue && Rating is "Hard" or "Good" or "Easy",
            Revision
        );
}
