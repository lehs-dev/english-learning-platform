using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed class AcademicLearner
{
    public Guid Id { get; set; }
    public string Payload { get; set; } = "";
}

internal sealed class AcademicLearnerAvatar
{
    public Guid LearnerId { get; init; }
    public Guid Revision { get; set; }
    public byte[] Content { get; set; } = [];
}

internal sealed class AcademicSession
{
    public Guid Id { get; set; }
    public Guid LearnerId { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string Payload { get; set; } = "";
}

internal sealed class AcademicAssignment
{
    public Guid Id { get; set; }
    public Guid CourseVersionId { get; set; }
    public Guid AuthorId { get; set; }
    public Guid LearnerId { get; set; }
    public string Title { get; set; } = "";
    public string Instructions { get; set; } = "";
    public string ActivityId { get; set; } = "";
    public DateTimeOffset AssignedAt { get; set; }
    public DateTimeOffset DueAt { get; set; }
    public Guid? BatchId { get; set; }
    public Guid? LessonId { get; set; }
    public decimal? PassPercent { get; set; }
    public Guid? Revision { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public string? Feedback { get; set; }
}

internal sealed class AcademicAssignmentBatch
{
    public Guid Id { get; init; }
    public Guid TeacherId { get; init; }
    public string Fingerprint { get; init; } = "";
}

internal sealed class AcademicSite
{
    public int Id { get; set; }
    public string Announcement { get; set; } = "";
}

internal static class AcademicMapping
{
    public static void ConfigureAcademicDemo(this ModelBuilder builder)
    {
        builder.ConfigureAcademicDiscussion();
        builder.ConfigureAcademicQuestions();
        builder.Entity<AcademicMaterialRow>(b =>
        {
            b.ToTable("StudyMaterials", "academic");
            b.Property(row => row.Id).HasMaxLength(240).UseCollation("Latin1_General_100_BIN2").ValueGeneratedNever();
            b.Property(row => row.Module).HasMaxLength(24);
            b.Property(row => row.Revision).IsConcurrencyToken();
            b.HasIndex(row => row.Module);
            b.HasIndex(row => row.VocabularyEntryId).IsUnique().HasFilter("[VocabularyEntryId] IS NOT NULL");
            b.HasOne<EStudy.Domain.Retention.VocabularyEntry>().WithMany().HasForeignKey(row => row.VocabularyEntryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AcademicLearner>(b =>
        {
            b.ToTable("Learners", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.HasOne<IdentityUser<Guid>>().WithOne().HasForeignKey<AcademicLearner>(row => row.Id)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AcademicLearnerAvatar>(b =>
        {
            b.ToTable("LearnerAvatars", "academic");
            b.HasKey(row => row.LearnerId);
            b.Property(row => row.LearnerId).ValueGeneratedNever();
            b.Property(row => row.Revision).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>().WithOne().HasForeignKey<AcademicLearnerAvatar>(row => row.LearnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<AcademicSession>(b =>
        {
            b.ToTable("Sessions", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.HasIndex(row => new { row.LearnerId, row.UpdatedAt });
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(row => row.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AcademicAssignment>(b =>
        {
            b.ToTable("Assignments", "academic", t => t.HasCheckConstraint("CK_AcademicAssignments_PassPercent", "[PassPercent] > 0 AND [PassPercent] <= 100"));
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Title).HasMaxLength(120);
            b.Property(row => row.Instructions).HasMaxLength(1200);
            b.Property(row => row.ActivityId).HasMaxLength(240);
            b.Property(row => row.Feedback).HasMaxLength(1200);
            b.Property(row => row.PassPercent).HasPrecision(5, 2);
            b.Property(row => row.Revision).IsConcurrencyToken();
            b.HasIndex(row => new { row.LearnerId, row.DueAt });
            b.HasIndex(row => new { row.AuthorId, row.DueAt });
            b.HasIndex(row => new { row.BatchId, row.LearnerId, row.ActivityId }).IsUnique().HasFilter("[BatchId] IS NOT NULL");
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(row => row.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(row => row.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<EStudy.Domain.Content.CourseVersion>().WithMany().HasForeignKey(row => row.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AcademicAssignmentBatch>().WithMany().HasForeignKey(row => row.BatchId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<EStudy.Domain.Content.Lesson>().WithMany().HasForeignKey(row => row.LessonId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AcademicAssignmentBatch>(b =>
        {
            b.ToTable("AssignmentBatches", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Fingerprint).HasMaxLength(64);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(row => row.TeacherId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AcademicSite>(b =>
        {
            b.ToTable("Site", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Announcement).HasMaxLength(400);
        });
        builder.Entity<XpLedgerEntry>().HasOne<AcademicSession>().WithMany()
            .HasForeignKey(entry => entry.AcademicSessionId).OnDelete(DeleteBehavior.Restrict);
    }
}
