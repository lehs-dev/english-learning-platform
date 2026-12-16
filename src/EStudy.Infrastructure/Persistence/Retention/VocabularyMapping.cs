using EStudy.Application.Retention;
using EStudy.Domain.Retention;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class VocabularyMapping
{
    public static void ConfigureVocabulary(this ModelBuilder builder)
    {
        builder.Entity<VocabularyEntry>(b =>
        {
            b.ToTable("VocabularyEntries", "retention", t =>
            {
                t.HasCheckConstraint(
                    "CK_VocabularyEntries_Rights",
                    "LEN(LTRIM(RTRIM([Source]))) > 0 AND LEN(LTRIM(RTRIM([LicenseCode]))) > 0 AND LEN(LTRIM(RTRIM([Attribution]))) > 0 AND LEN(LTRIM(RTRIM([LicenseEvidence]))) > 0"
                );
                t.HasCheckConstraint(
                    "CK_VocabularyEntries_AudioRights",
                    "([AudioUrl] IS NULL AND [AudioAccent] IS NULL AND [AudioSource] IS NULL AND [AudioLicenseCode] IS NULL AND [AudioAttribution] IS NULL AND [AudioLicenseEvidence] IS NULL) OR ([AudioUrl] IS NOT NULL AND [AudioUrl] LIKE '/api/v1/media/%' AND LEN([AudioUrl]) = 50 AND TRY_CONVERT(uniqueidentifier, SUBSTRING([AudioUrl],15,36)) IS NOT NULL AND [AudioAccent] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioAccent]))) > 0 AND [AudioSource] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioSource]))) > 0 AND [AudioLicenseCode] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioLicenseCode]))) > 0 AND [AudioAttribution] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioAttribution]))) > 0 AND [AudioLicenseEvidence] IS NOT NULL AND LEN(LTRIM(RTRIM([AudioLicenseEvidence]))) > 0)"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.LanguageCode)
                .HasMaxLength(16)
                .UseCollation("Latin1_General_100_BIN2")
                .IsRequired();
            b.Property(x => x.NormalizedTerm)
                .HasMaxLength(200)
                .UseCollation("Latin1_General_100_BIN2")
                .IsRequired();
            b.Property(x => x.SenseKey)
                .HasMaxLength(128)
                .UseCollation("Latin1_General_100_BIN2")
                .IsRequired();
            b.Property(x => x.DisplayTerm).HasMaxLength(200).IsRequired();
            b.Property(x => x.Meaning).HasMaxLength(2000).IsRequired();
            b.Property(x => x.PartOfSpeech).HasMaxLength(32);
            b.Property(x => x.Ipa).HasMaxLength(200);
            b.Property(x => x.Example).HasMaxLength(2000);
            b.Property(x => x.Source).HasMaxLength(1000).IsRequired();
            b.Property(x => x.LicenseCode).HasMaxLength(128).IsRequired();
            b.Property(x => x.Attribution).HasMaxLength(1000).IsRequired();
            b.Property(x => x.LicenseEvidence).HasMaxLength(1000).IsRequired();
            b.Property(x => x.AudioAssetId)
                .HasColumnName("AudioUrl")
                .HasConversion(
                    value => VocabularyAudioPath.Format(value),
                    path => VocabularyAudioPath.Parse(path)
                )
                .HasMaxLength(1000);
            b.Property(x => x.AudioAccent).HasMaxLength(32);
            b.Property(x => x.AudioSource).HasMaxLength(1000);
            b.Property(x => x.AudioLicenseCode).HasMaxLength(128);
            b.Property(x => x.AudioAttribution).HasMaxLength(1000);
            b.Property(x => x.AudioLicenseEvidence).HasMaxLength(1000);
            b.Property(x => x.Rev).IsConcurrencyToken();
            b.HasIndex(x => new
                {
                    x.LanguageCode,
                    x.NormalizedTerm,
                    x.SenseKey,
                })
                .IsUnique();
            b.HasIndex(x => x.NormalizedTerm);
        });
        builder.Entity<LearnerVocabulary>(b =>
        {
            b.ToTable("LearnerVocabulary", "retention", t =>
            {
                t.HasCheckConstraint(
                    "CK_LearnerVocabulary_Stage",
                    "[Stage] BETWEEN 0 AND 6"
                );
                t.HasCheckConstraint(
                    "CK_LearnerVocabulary_Utc",
                    "DATEPART(TZOFFSET, [DueAt]) = 0 AND DATEPART(TZOFFSET, [AddedAt]) = 0 AND ([LastReviewedAt] IS NULL OR DATEPART(TZOFFSET, [LastReviewedAt]) = 0)"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PolicyVersion).HasMaxLength(128).IsRequired();
            b.Property(x => x.Revision)
                .HasColumnName("Rev")
                .IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<VocabularyEntry>()
                .WithMany()
                .HasForeignKey(x => x.EntryId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.UserId, x.EntryId })
                .IsUnique()
                .HasDatabaseName("UX_LearnerVocabulary_UserId_EntryId");
            b.HasIndex(x => new
            {
                x.UserId,
                x.IsSuspended,
                x.DueAt,
                x.Id,
            });
        });
    }
}
