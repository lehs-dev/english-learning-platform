namespace EStudy.Application.Content.Materials;

public sealed class StudyMaterialState
{
    public string Id { get; init; } = "";
    public string Module { get; init; } = "";
    public Guid Revision { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
    public bool IsArchived { get; set; }
    public string? PublishedJson { get; set; }
    public string? DraftJson { get; set; }
    public Guid? VocabularyEntryId { get; set; }
}
