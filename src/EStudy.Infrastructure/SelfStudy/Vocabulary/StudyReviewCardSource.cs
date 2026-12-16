using EStudy.Application.SelfStudy;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Content.Materials;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.SelfStudy.Vocabulary;

internal sealed class StudyReviewCardSource(
    StudyDbContext db,
    StudyMaterialQueries materials
) : IStudyReviewCardSource
{
    public async Task<LearnerVocabulary?> FindSavedAsync(
        Guid learnerId,
        string itemId,
        CancellationToken ct
    )
    {
        var entryId = await materials.ReviewEntryIdAsync(itemId, ct);
        return entryId is null
            ? null
            : await db.Set<LearnerVocabulary>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    card =>
                        card.UserId == learnerId
                        && card.EntryId == entryId.Value
                        && !card.IsSuspended,
                    ct
                );
    }
}
