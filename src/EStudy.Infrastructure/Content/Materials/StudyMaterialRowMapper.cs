using EStudy.Application.Content.Materials;
using EStudy.Infrastructure.Persistence.SelfStudy;

namespace EStudy.Infrastructure.Content.Materials;

internal static class StudyMaterialRowMapper
{
    internal static StudyMaterialState? Capture(StudyMaterialRow? row) =>
        row is null
            ? null
            : new()
            {
                Id = row.Id,
                Module = row.Module,
                Revision = row.Revision,
                UpdatedAt = row.UpdatedAt,
                Version = row.Version,
                IsArchived = row.IsArchived,
                PublishedJson = row.Published,
                DraftJson = row.Draft,
                VocabularyEntryId = row.VocabularyEntryId,
            };

    internal static void Apply(StudyMaterialState state, StudyMaterialRow row)
    {
        row.Revision = state.Revision;
        row.UpdatedAt = state.UpdatedAt;
        row.Version = state.Version;
        row.IsArchived = state.IsArchived;
        row.Published = state.PublishedJson;
        row.Draft = state.DraftJson;
        row.VocabularyEntryId = state.VocabularyEntryId;
    }
}
