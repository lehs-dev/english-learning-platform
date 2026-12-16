namespace EStudy.Application.Content.Materials;

public sealed record StudyMaterialList(
    StudyMaterialSummary[] Items,
    bool CanEdit,
    bool CanArchive,
    IEnumerable<StudyMaterialVideo> Videos
);
