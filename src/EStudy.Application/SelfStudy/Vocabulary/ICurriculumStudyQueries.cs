namespace EStudy.Application.SelfStudy.Vocabulary;

public interface ICurriculumStudyQueries
{
    Task<CurriculumVocabularyResponse> CurriculumVocabularyAsync(
        Guid learner,
        Guid groupId,
        CancellationToken ct
    );
}
