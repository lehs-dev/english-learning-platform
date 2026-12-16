using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.Discussions;
using EStudy.Infrastructure.Persistence.QuestionBank;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.SelfStudy;

internal static class SelfStudyEntityConfiguration
{
    public static void ConfigureSelfStudy(this ModelBuilder builder)
    {
        builder.ConfigureDiscussions();
        builder.ConfigureQuestionBank();
        builder.Entity<StudyMaterialRow>(b =>
        {
            b.ToTable("StudyMaterials", "academic");
            b.Property(row => row.Id)
                .HasMaxLength(240)
                .UseCollation("Latin1_General_100_BIN2")
                .ValueGeneratedNever();
            b.Property(row => row.Module).HasMaxLength(24);
            b.Property(row => row.Revision).IsConcurrencyToken();
            b.HasIndex(row => row.Module);
            b.HasIndex(row => row.VocabularyEntryId)
                .IsUnique()
                .HasFilter("[VocabularyEntryId] IS NOT NULL");
            b.HasOne<EStudy.Domain.Retention.VocabularyEntry>()
                .WithMany()
                .HasForeignKey(row => row.VocabularyEntryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LearnerStudyProfileRow>(b =>
        {
            b.ToTable("Learners", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.HasOne<IdentityUser<Guid>>()
                .WithOne()
                .HasForeignKey<LearnerStudyProfileRow>(row => row.Id)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LearnerAvatarRow>(b =>
        {
            b.ToTable("LearnerAvatars", "academic");
            b.HasKey(row => row.LearnerId);
            b.Property(row => row.LearnerId).ValueGeneratedNever();
            b.Property(row => row.Revision).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>()
                .WithOne()
                .HasForeignKey<LearnerAvatarRow>(row => row.LearnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<SelfStudySessionRow>(b =>
        {
            b.ToTable("Sessions", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.HasIndex(row => new { row.LearnerId, row.UpdatedAt });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(row => row.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LegacyAssignmentRow>(b =>
        {
            b.ToTable("Assignments", "academic", t =>
                t.HasCheckConstraint(
                    "CK_AcademicAssignments_PassPercent",
                    "[PassPercent] > 0 AND [PassPercent] <= 100"
                )
            );
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Title).HasMaxLength(120);
            b.Property(row => row.Instructions).HasMaxLength(1200);
            b.Property(row => row.ActivityId).HasMaxLength(240);
            b.Property(row => row.Feedback).HasMaxLength(1200);
            b.Property(row => row.PassPercent).HasPrecision(5, 2);
            b.Property(row => row.Revision).IsConcurrencyToken();
            b.HasIndex(row => new { row.LearnerId, row.DueAt });
            b.HasIndex(row => new { row.AuthorId, row.DueAt });
            b.HasIndex(row => new
                {
                    row.BatchId,
                    row.LearnerId,
                    row.ActivityId,
                })
                .IsUnique()
                .HasFilter("[BatchId] IS NOT NULL");
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(row => row.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(row => row.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<EStudy.Domain.Content.CourseVersion>()
                .WithMany()
                .HasForeignKey(row => row.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<LegacyAssignmentBatchRow>()
                .WithMany()
                .HasForeignKey(row => row.BatchId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<EStudy.Domain.Content.Lesson>()
                .WithMany()
                .HasForeignKey(row => row.LessonId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LegacyAssignmentBatchRow>(b =>
        {
            b.ToTable("AssignmentBatches", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Fingerprint).HasMaxLength(64);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(row => row.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<SiteAnnouncementRow>(b =>
        {
            b.ToTable("Site", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Announcement).HasMaxLength(400);
        });
        builder
            .Entity<XpLedgerEntry>()
            .HasOne<SelfStudySessionRow>()
            .WithMany()
            .HasForeignKey(entry => entry.AcademicSessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
