using EStudy.Application.Identity;
using EStudy.Domain.SelfStudy.Materials;
using static EStudy.Application.Content.Materials.StudyMaterialContentCodec;

namespace EStudy.Application.Content.Materials;

public sealed class StudyMaterialQueryService(
    IStudyMaterialReader reader,
    IStudyMaterialCatalog catalog,
    IStudyMaterialPersistence persistence
)
{
    public async Task<StudyMaterialList> ListAsync(
        Actor actor,
        CancellationToken ct
    )
    {
        StudyMaterialAccess.RequireRead(actor);
        var originals = await reader.OriginalsAsync(ct);
        var rows = await reader.ReadStatesAsync(null, ct);
        var items = originals
            .Keys.Concat(rows.Keys)
            .Distinct(StringComparer.Ordinal)
            .Select(id =>
                StudyMaterialProjection.Summary(
                    originals.GetValueOrDefault(id),
                    rows.GetValueOrDefault(id)
                )
            )
            .OrderByDescending(item => item.UpdatedAt)
            .ThenBy(item => item.Module)
            .ThenBy(item => item.Title)
            .ToArray();
        return new StudyMaterialList(
            items,
            actor.Has(Permissions.Publish),
            actor.Has(Permissions.Unpublish),
            catalog.Videos.Values.Select(video => new StudyMaterialVideo(
                video.Key,
                video.Title,
                video.Cues,
                reader.Lessons["video/" + video.Key].Data.Pairs
            ))
        );
    }

    public async Task<StudyMaterialDetailResponse> DetailAsync(
        Actor actor,
        string? id,
        CancellationToken ct
    )
    {
        StudyMaterialAccess.RequireRead(actor);
        id = StudyMaterialAccess.ValidateId(id);
        var row = await persistence.FindAsync(id, ct);
        var original = await catalog.FindOriginalAsync(id, ct);
        return StudyMaterialProjection.Detail(original, row);
    }

    public async Task<IReadOnlyList<LearnerLesson>> LearnerLessonsAsync(
        Guid learner,
        string? module,
        CancellationToken ct
    )
    {
        module = StudyMaterialAccess.LearnerModule(module);
        var rows = await reader.ReadStatesAsync(module, ct);
        var open = rows.Values.Any(row =>
            row.IsArchived || row.PublishedJson != null
        )
            ? await reader.OpenModesAsync(learner, ct)
            : [];
        var lessons = new List<LearnerLesson>();
        foreach (
            var id in reader
                .Lessons.Values.Where(item => item.Module == module)
                .Select(item => item.Id)
                .Concat(rows.Keys)
                .Distinct(StringComparer.Ordinal)
        )
        {
            var row = rows.GetValueOrDefault(id);
            var original = reader.Lessons.GetValueOrDefault(id);
            var data = Decode(row?.PublishedJson) ?? original?.Data;
            if (
                data is null
                || row?.IsArchived == true && !open.ContainsKey(id)
            )
                continue;
            var material = new StudyMaterial(id, module, data);
            var modes = (
                row?.PublishedJson is null
                    ? reader.LessonActivities(id)
                    : StudyMaterialActivityFactory.Create(material, row.Version)
            ).ToArray();
            var video = data.MediaKey is null
                ? null
                : catalog.Videos[data.MediaKey];
            lessons.Add(
                StudyMaterialProjection.Lesson(
                    material,
                    row,
                    modes,
                    open.GetValueOrDefault(id) ?? [],
                    video
                )
            );
        }
        return lessons;
    }
}
