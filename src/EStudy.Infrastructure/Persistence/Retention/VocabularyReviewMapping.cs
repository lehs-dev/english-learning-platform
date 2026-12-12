using EStudy.Domain.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class VocabularyReviewMapping
{
    public static void ConfigureReview(this ModelBuilder builder)
    {
        builder.Entity<VocabularyReviewLog>(b =>
        {
            b.ToTable("ReviewLogs", "retention", t =>
            {
                t.HasCheckConstraint(
                    "CK_ReviewLogs_Stages",
                    "[PreviousStage] BETWEEN 0 AND 6 AND [NextStage] BETWEEN 0 AND 6"
                );
                t.HasCheckConstraint(
                    "CK_ReviewLogs_Rating",
                    "[Rating] IN ('Again','Hard','Good','Easy')"
                );
                t.HasCheckConstraint(
                    "CK_ReviewLogs_Due",
                    "[NextDueAt] >= [ReviewedAt] AND (([WasDue] = 1 AND [PreviousDueAt] <= [ReviewedAt]) OR ([WasDue] = 0 AND [PreviousDueAt] > [ReviewedAt]))"
                );
                t.HasCheckConstraint(
                    "CK_ReviewLogs_Utc",
                    "DATEPART(TZOFFSET, [PreviousDueAt]) = 0 AND DATEPART(TZOFFSET, [NextDueAt]) = 0 AND DATEPART(TZOFFSET, [ReviewedAt]) = 0"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.RequestKey)
                .HasMaxLength(64)
                .IsUnicode(false)
                .UseCollation("Latin1_General_100_BIN2")
                .IsRequired();
            b.Property(x => x.PayloadHash)
                .HasMaxLength(64)
                .IsUnicode(false)
                .IsFixedLength()
                .IsRequired();
            b.Property(x => x.Rating)
                .HasMaxLength(16)
                .UseCollation("Latin1_General_100_BIN2")
                .IsRequired();
            b.Property(x => x.PolicyVersion).HasMaxLength(128).IsRequired();
            b.HasOne<LearnerVocabulary>()
                .WithMany()
                .HasForeignKey(x => x.LearnerVocabularyId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.LearnerVocabularyId, x.RequestKey })
                .IsUnique()
                .HasDatabaseName("UX_ReviewLogs_Item_RequestKey");
            b.HasIndex(x => new
            {
                x.LearnerVocabularyId,
                x.ReviewedAt,
                x.Id,
            });
            b.HasIndex(x => new { x.LearnerVocabularyId, x.PreviousRevision })
                .IsUnique()
                .HasFilter("[PreviousRevision] IS NOT NULL");
        });
    }
}
