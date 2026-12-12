using EStudy.Domain.Retention;

namespace EStudy.Application.SelfStudy;

public interface IStudyReviewCardSource
{
    Task<LearnerVocabulary?> FindSavedAsync(
        Guid learnerId,
        string itemId,
        CancellationToken ct
    );
}
