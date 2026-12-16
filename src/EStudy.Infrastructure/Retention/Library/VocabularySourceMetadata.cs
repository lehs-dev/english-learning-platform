namespace EStudy.Infrastructure.Retention.Library;

/// <summary>Persisted provenance and sense identifiers shared by readers and seed commands.</summary>
internal static class VocabularySourceMetadata
{
    internal const string LegacySource = "EStudy V3 · Từ vựng mẫu";
    internal const string AuthoredLicense = "EStudy-Authored-Development-Demo";
    internal const string AuthoredSource = "EStudy V6.2 · Học liệu từ vựng";
    internal const string AuthoredAttribution =
        "Nội dung tự biên soạn cho EStudy";
    internal const string AuthoredEvidence =
        "Học liệu EStudy trong docs/estudy-demo-v6.2 và AcademicDemo/catalog.json";
    internal const string PrimarySenseKey = "v62-primary";
    internal const string ManagedSenseKey = "academic-cms-v1";
    internal const string WorkbookSource =
        "Oxford 5000 A1–C1 · Excel DRAFT do chủ dự án cung cấp";
    internal const string WorkbookLicense = "OwnerProvided-LocalAcademicDemo";
    internal const string WorkbookAttribution =
        "Oxford 5000 (danh sách từ); nghĩa tiếng Việt và IPA theo tệp Excel đã cung cấp";
    internal const string WorkbookEvidence =
        "Oxford-5000-A1-C1.DRAFT.xlsx, sheet Oxford 5000, SHA-256 94413b8b67649e7633cb8ce45f8408fe3d1de9b162b8d42ccba462547f63162e. Local academic demo input.";
}
