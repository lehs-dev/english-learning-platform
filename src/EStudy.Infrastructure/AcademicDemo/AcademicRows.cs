using EStudy.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed class AcademicLearner
{
    public Guid Id { get; set; }
    public string Payload { get; set; } = "";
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
        builder.Entity<AcademicLearner>(b =>
        {
            b.ToTable("Learners", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.HasOne<IdentityUser<Guid>>().WithOne().HasForeignKey<AcademicLearner>(row => row.Id)
                .OnDelete(DeleteBehavior.Restrict);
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
            b.ToTable("Assignments", "academic");
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Title).HasMaxLength(120);
            b.Property(row => row.Instructions).HasMaxLength(1200);
            b.Property(row => row.ActivityId).HasMaxLength(240);
            b.HasIndex(row => new { row.LearnerId, row.DueAt });
            b.HasIndex(row => new { row.AuthorId, row.DueAt });
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(row => row.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>().WithMany().HasForeignKey(row => row.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<EStudy.Domain.Content.CourseVersion>().WithMany().HasForeignKey(row => row.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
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
