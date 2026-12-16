namespace EStudy.Infrastructure.Persistence.SelfStudy;

internal sealed class StudyMaterialRow
{
    public string Id { get; init; } = "";
    public string Module { get; init; } = "";
    public Guid Revision { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
    public bool IsArchived { get; set; }
    public string? Published { get; set; }
    public string? Draft { get; set; }
    public Guid? VocabularyEntryId { get; set; }
}
