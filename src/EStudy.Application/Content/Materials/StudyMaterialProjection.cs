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
}
