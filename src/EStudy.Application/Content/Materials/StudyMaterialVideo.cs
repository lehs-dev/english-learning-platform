using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Application.Content.Materials;

public sealed record StudyMaterialVideo(
    string Key,
    string Title,
    StudyVideoCue[] Cues,
    StudyMaterialPair[]? Pairs
);
