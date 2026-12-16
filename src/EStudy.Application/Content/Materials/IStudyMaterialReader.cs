using EStudy.Domain.SelfStudy;
using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Application.Content.Materials;

public interface IStudyMaterialReader
{
    IReadOnlyDictionary<string, StudyMaterial> Lessons { get; }
    IEnumerable<StudyActivityDefinition> LessonActivities(string id);
    Task<Dictionary<string, StudyMaterial>> OriginalsAsync(
        CancellationToken ct
    );
    Task<Dictionary<string, StudyMaterialState>> ReadStatesAsync(
        string? module,
        CancellationToken ct
    );
    Task<Dictionary<string, string[]>> OpenModesAsync(
        Guid learner,
        CancellationToken ct
    );
}
