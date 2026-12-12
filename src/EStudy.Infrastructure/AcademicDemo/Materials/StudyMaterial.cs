namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record StudyMaterial(
    string Id,
    string Module,
    StudyMaterialContent Data,
    Guid? VocabularyEntryId = null
)
{
    public bool IsSentenceTranslation =>
        Id.StartsWith("luyen-dich-thuat/tung-cau/", StringComparison.Ordinal);
}
