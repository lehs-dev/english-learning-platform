using EStudy.Application.Identity;

namespace EStudy.Application.Content.Materials;

public interface IStudyMaterialQueries
{
    Task<object> ListAsync(Actor actor, CancellationToken ct);
    Task<StudyMaterialDetailResponse> DetailAsync(
        Actor actor,
        string? id,
        CancellationToken ct
    );
    Task<object> LearnerLessonsAsync(
        Guid learner,
        string? module,
        CancellationToken ct
    );
}
