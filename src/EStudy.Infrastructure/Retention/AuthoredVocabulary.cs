using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.Retention.Library;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention;

internal static class AuthoredVocabulary
{
    public static IQueryable<VocabularyEntry> Active(
        StudyDbContext db,
        bool includeAcademic = false,
        bool includeArchived = false
    ) =>
        (
            includeArchived
                ? db.Set<VocabularyEntry>().AsNoTracking()
                : Available(db)
        ).Where(entry =>
            entry.RetiredAt == null
            && (
                (
                    (
                        EF.Functions.Collate(
                            entry.Source,
                            "Latin1_General_100_BIN2"
                        ) == VocabularySourceMetadata.LegacySource
                        || includeAcademic
                            && EF.Functions.Collate(
                                entry.Source,
                                "Latin1_General_100_BIN2"
                            ) == VocabularySourceMetadata.AuthoredSource
                    )
                    && EF.Functions.Collate(
                        entry.LicenseCode,
                        "Latin1_General_100_BIN2"
                    ) == VocabularySourceMetadata.AuthoredLicense
                )
                || (
                    includeAcademic
                    && EF.Functions.Collate(
                        entry.Source,
                        "Latin1_General_100_BIN2"
                    ) == VocabularySourceMetadata.WorkbookSource
                    && EF.Functions.Collate(
                        entry.LicenseCode,
                        "Latin1_General_100_BIN2"
                    ) == VocabularySourceMetadata.WorkbookLicense
                )
            )
        );

    internal static IQueryable<VocabularyEntry> Available(StudyDbContext db) =>
        db.Set<VocabularyEntry>()
            .AsNoTracking()
            .Where(entry =>
                !db.Set<StudyMaterialRow>()
                    .Any(row =>
                        row.VocabularyEntryId == entry.Id && row.IsArchived
                    )
            );
}
