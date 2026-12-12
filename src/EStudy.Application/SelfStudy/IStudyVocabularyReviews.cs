using EStudy.Domain.Retention;

namespace EStudy.Application.SelfStudy;

public interface IStudyVocabularyReviews
{
    Task<int> RecordAsync(
        Guid learnerId,
        Guid sessionId,
        string itemId,
        RecallRating rating,
        DateTimeOffset now,
        CancellationToken ct
    );
}
