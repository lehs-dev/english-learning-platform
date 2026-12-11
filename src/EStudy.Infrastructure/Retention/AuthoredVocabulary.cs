using EStudy.Domain.Retention;
using EStudy.Infrastructure.AcademicDemo;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Retention;

internal static class AuthoredVocabulary
{
    public static IQueryable<VocabularyEntry> Active(StudyDbContext db, bool includeAcademic = false) => db.Set<VocabularyEntry>().AsNoTracking()
        .Where(entry => entry.RetiredAt == null &&
            (((EF.Functions.Collate(entry.Source, "Latin1_General_100_BIN2") == LocalDemoVocabulary.Source ||
               includeAcademic && EF.Functions.Collate(entry.Source, "Latin1_General_100_BIN2") == AcademicVocabulary.Source) &&
              EF.Functions.Collate(entry.LicenseCode, "Latin1_General_100_BIN2") == LocalDemoVocabulary.LicenseCode) ||
             (includeAcademic && EF.Functions.Collate(entry.Source, "Latin1_General_100_BIN2") == AcademicVocabulary.WorkbookSource &&
              EF.Functions.Collate(entry.LicenseCode, "Latin1_General_100_BIN2") == AcademicVocabulary.WorkbookLicense)));
}
