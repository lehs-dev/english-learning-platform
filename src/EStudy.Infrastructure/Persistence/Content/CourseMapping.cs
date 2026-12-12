using EStudy.Domain.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class CourseMapping
{
    internal static void ConfigureCourseAccess(this ModelBuilder builder)
    {
        builder.Entity<CourseVersionAccessBlock>(b =>
        {
            b.ToTable("CourseVersionAccessBlocks", "content", table =>
            {
                table.HasCheckConstraint(
                    "CK_CourseVersionAccessBlocks_Kind",
                    "[Kind] = 'EmergencyTakedown'"
                );
                table.HasCheckConstraint(
                    "CK_CourseVersionAccessBlocks_Reason",
                    "LEN([Reason]) BETWEEN 1 AND 1000"
                );
                table.HasCheckConstraint(
                    "CK_CourseVersionAccessBlocks_Utc",
                    "DATEPART(TZOFFSET, [BlockedAt]) = 0"
                );
            });
            b.HasKey(block => block.Id);
            b.Property(block => block.Id).ValueGeneratedNever();
            b.HasIndex(block => block.CourseVersionId).IsUnique();
            b.Property(block => block.Kind)
                .HasConversion<string>()
                .HasMaxLength(32);
            b.Property(block => block.Reason).HasMaxLength(1000).IsRequired();
            b.Property(block => block.RequestKey).HasMaxLength(64).IsRequired();
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(block => block.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(block => block.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static void ConfigureCourses(this ModelBuilder builder)
    {
        builder.Entity<Topic>(b =>
        {
            b.ToTable("Topics", "content");
            b.HasKey(t => t.Id);
            b.Property(t => t.Id).ValueGeneratedNever();
            b.Property(t => t.Slug).IsRequired().HasMaxLength(160);
            b.Property(t => t.Name).IsRequired().HasMaxLength(160);
            b.HasIndex(t => t.Slug).IsUnique();
            b.HasData(Topic.Catalogue);
        });

        builder.Entity<CourseVersion>(b =>
        {
            b.ToTable("CourseVersions", "content", t =>
            {
                t.HasCheckConstraint(
                    "CK_CourseVersions_Threshold",
                    "[PassThresholdOverride] BETWEEN 0 AND 100"
                );
                t.HasCheckConstraint(
                    "CK_CourseVersions_PriceVnd",
                    "[PriceVnd] >= 0"
                );
            });
            b.HasKey(c => c.Id);
            b.Property(c => c.PassThresholdOverride).HasPrecision(9, 6);
            b.HasAlternateKey(c => new { c.CourseId, c.Id });
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(c => new { c.CourseId, c.BasedOnVersionId })
                .HasPrincipalKey(c => new { c.CourseId, c.Id })
                .OnDelete(DeleteBehavior.Restrict);
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Title).IsRequired().HasMaxLength(160);
            b.Property(c => c.Level).HasConversion<string>().HasMaxLength(8);
            b.Property(c => c.Summary).HasMaxLength(2000);
            b.Property(c => c.Objective).HasMaxLength(1000);
            b.Property(c => c.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(c => c.ReviewNote).HasMaxLength(2000);
            b.Property(c => c.Revision).IsConcurrencyToken();
            b.HasIndex(c => new { c.CourseId, c.Number }).IsUnique();
            b.HasIndex(c => new { c.Status, c.PublishedAt });
            b.HasIndex(c => c.AuthorId);
            // One cascade path to Lessons only (CourseVersions → Sections →
            // Lessons): the direct CourseVersions → Lessons FK must not
            // cascade, or SQL Server rejects the migration with error 1785
            // (multiple cascade paths). Deletes still reach Lessons through
            // Sections; this FK only keeps the flat Lessons navigation.
            b.HasMany(c => c.Lessons)
                .WithOne()
                .HasForeignKey("CourseVersionId")
                .IsRequired()
                .OnDelete(DeleteBehavior.NoAction);
            b.Navigation(c => c.Lessons)
                .HasField("_lessons")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.Sections)
                .WithOne()
                .HasForeignKey("CourseVersionId")
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(c => c.Sections)
                .HasField("_sections")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.Topics)
                .WithMany()
                .UsingEntity<Dictionary<string, object>>(
                    "VersionTopics",
                    j => j.HasOne<Topic>().WithMany().HasForeignKey("TopicId"),
                    j =>
                        j.HasOne<CourseVersion>()
                            .WithMany()
                            .HasForeignKey("CourseVersionId"),
                    j =>
                    {
                        j.ToTable("VersionTopics", "content");
                        j.HasKey("CourseVersionId", "TopicId");
                    }
                );
            b.Navigation(c => c.Topics)
                .HasField("_topics")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(c => c.ReviewRequests)
                .WithOne()
                .HasForeignKey(r => r.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Navigation(c => c.ReviewRequests)
                .HasField("_reviewRequests")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}
