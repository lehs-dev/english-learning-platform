using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Domain.SelfStudy;
using EStudy.Infrastructure.Content.Materials;
using EStudy.Infrastructure.SelfStudy.Curricula;
using EStudy.Infrastructure.SelfStudy.Profiles;

namespace EStudy.Infrastructure.SelfStudy.Catalog;

internal sealed class StudyActivitySource(
    LearnerStudyProfileStore profiles,
    VocabularyStudyActivityService vocabulary,
    CurriculumStudyQueries curriculum,
    StudyMaterialQueries materials
) : IStudyActivitySource
{
    public async Task RequireReadyLearnerAsync(
        Guid learnerId,
        CancellationToken ct
    )
    {
        var (_, profile) = await profiles.LoadRowAsync(learnerId, ct);
        LearnerStudyProfilePolicy.RequireOnboarded(profile);
    }

    public async Task<StudyActivityDefinition> ResolveAsync(
        Guid learnerId,
        StartStudySessionRequest request,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        if (
            request.ActivityId.StartsWith(
                CurriculumVocabularyActivityFactory.ActivityPrefix,
                StringComparison.Ordinal
            )
        )
            return await curriculum.CurriculumVocabularyActivityAsync(
                learnerId,
                request,
                ct
            );
        if (request.ActivityId.StartsWith("tu-vung/", StringComparison.Ordinal))
        {
            var (_, profile) = await profiles.LoadRowAsync(learnerId, ct);
            return await vocabulary.ResolveAsync(
                learnerId,
                request,
                profile,
                now,
                ct
            );
        }
        return await materials.FindActivityAsync(
            request.ActivityId,
            request.Mode,
            ct
        ) ?? throw SelfStudyErrors.Missing();
    }
}
