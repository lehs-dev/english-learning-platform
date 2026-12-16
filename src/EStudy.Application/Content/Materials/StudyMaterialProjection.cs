using EStudy.Domain.SelfStudy;
using EStudy.Domain.SelfStudy.Materials;
using static EStudy.Application.Content.Materials.StudyMaterialContentCodec;

namespace EStudy.Application.Content.Materials;

public static class StudyMaterialProjection
{
    public static StudyMaterialDetailResponse Detail(
        StudyMaterial? original,
        StudyMaterialState? row
    ) =>
        new(
            Summary(original, row),
            Decode(row?.DraftJson)
                ?? Decode(row?.PublishedJson)
                ?? original!.Data
        );

    public static StudyMaterialSummary Summary(
        StudyMaterial? original,
        StudyMaterialState? row
    )
    {
        var published = Decode(row?.PublishedJson) ?? original?.Data;
        var data = Decode(row?.DraftJson)
            ?? published
            ?? throw StudyMaterialErrors.Missing();
        return new(
            row?.Id ?? original!.Id,
            row?.Module ?? original!.Module,
            data.Title!,
            data.Level,
            row?.IsArchived == true ? "Archived"
                : published is null ? "Draft"
                : "Published",
            row?.DraftJson is not null,
            row?.Revision,
            row?.UpdatedAt
        );
    }

    internal static LearnerLesson Lesson(
        StudyMaterial material,
        StudyMaterialState? state,
        StudyActivityDefinition[] activities,
        string[] pinnedModes,
        StudyVideo? video
    )
    {
        var (id, module, data, _) = material;
        var archived = state?.IsArchived == true;
        // A learner can finish a pinned mode even after it has been removed.
        var modes = archived
            ? pinnedModes
            : activities
                .Select(activity => activity.Mode)
                .Union(pinnedModes)
                .ToArray();
        var pairs = data.Pairs ?? [];
        var translations =
            module == "Pronunciation"
            || module == "Reading" && !material.IsSentenceTranslation
                ? pairs
                    .Select(pair => new LessonTranslation(pair.En, pair.Vi))
                    .ToArray()
                : null;
        return new(
            id,
            module,
            data.Title,
            data.Level,
            data.Topic,
            data.Body,
            data.Symbol,
            data.Examples,
            data.Notes,
            modes,
            archived
                ? null
                : activities.ToDictionary(activity => activity.Mode, Practice),
            module == "Grammar" ? data.Questions?.Length ?? 0 : pairs.Length,
            archived,
            translations,
            video is null
                ? null
                : new LessonVideo(
                    video.Path,
                    video.Duration,
                    state?.PublishedJson is not null,
                    video
                        .Cues.Select(
                            (cue, index) =>
                                new LessonCaption(
                                    cue.Start,
                                    cue.End,
                                    pairs[index].En,
                                    pairs[index].Vi
                                )
                        )
                        .ToArray()
                )
        );
    }

    private static LessonPractice Practice(StudyActivityDefinition activity)
    {
        var first = activity.Items[0];
        var sample =
            activity.Mode is "listen" or "contrast"
                ? new PracticeSample(first.Id, first.Audio, first.Cue)
            : first.Cue.HasValue ? new PracticeSample(first.Id, null, first.Cue)
            : null;
        return new(
            activity.Items.Length,
            activity.Items.Any(item => item.Type is "text" or "choice"),
            sample
        );
    }
}
