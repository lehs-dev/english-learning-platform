using EStudy.Domain.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class CourseRatingMapping
{
    internal static void ConfigureCourseReviews(this ModelBuilder builder)
    {
        builder.Entity<PublicationWindow>(b =>
        {
            b.ToTable("Publications", "content", t =>
            {
                t.HasCheckConstraint(
                    "CK_Publications_Time",
                    "[EndedAt] IS NULL OR [PublishedAt] IS NULL OR [EndedAt] >= [PublishedAt]"
                );
                t.HasCheckConstraint(
                    "CK_Publications_Provenance",
                    "([Provenance] = 'Tracked' AND [PublisherId] IS NOT NULL AND [PublishedAt] IS NOT NULL) OR "
                        + "([Provenance] = 'LegacyStatus' AND [PublisherId] IS NULL)"
                );
            });
            b.HasKey(p => p.Id);
            b.Property(p => p.Id).ValueGeneratedNever();
            b.Property(p => p.Provenance)
                .HasConversion<string>()
                .HasMaxLength(32);
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(p => new { p.CourseId, p.CourseVersionId })
                .HasPrincipalKey(v => new { v.CourseId, v.Id })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(p => p.PublisherId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(p => p.CourseVersionId).IsUnique();
            b.HasIndex(p => p.CourseId)
                .IsUnique()
                .HasFilter("[EndedAt] IS NULL")
                .HasDatabaseName("UX_Publications_ActiveCourse");
        });

        builder.Entity<EditorialReviewRequest>(b =>
        {
            b.ToTable("ReviewRequests", "content", t =>
            {
                t.HasCheckConstraint("CK_ReviewRequests_Round", "[Round] >= 1");
                t.HasCheckConstraint(
                    "CK_ReviewRequests_Decision",
                    "([Status] = 'Open' AND [DecidedAt] IS NULL AND [DecidedBy] IS NULL AND [Reason] IS NULL) OR "
                        + "([Status] = 'Returned' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NOT NULL AND LEN([Reason]) > 0) OR "
                        + "([Status] = 'Approved' AND [DecidedAt] IS NOT NULL AND [DecidedBy] IS NOT NULL AND [Reason] IS NULL)"
                );
            });
            b.HasKey(r => r.Id);
            b.Property(r => r.Id).ValueGeneratedNever();
            b.Property(r => r.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(r => r.Reason).HasMaxLength(2000);
            b.Property(r => r.Revision).IsConcurrencyToken();
            b.Property(r => r.AssignmentRevision).IsConcurrencyToken();
            b.HasIndex(r => new { r.CourseVersionId, r.Round }).IsUnique();
            b.HasIndex(r => r.CourseVersionId)
                .IsUnique()
                .HasFilter("[DecidedAt] IS NULL");
            b.HasIndex(r => new
            {
                r.Status,
                r.SubmittedAt,
                r.Id,
            });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(r => r.SubmittedBy)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(r => r.DecidedBy)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(r => r.AssignedReviewerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne(r => r.SubmissionAudit)
                .WithOne()
                .HasForeignKey<EditorialReviewSubmission>(a =>
                    a.ReviewRequestId
                )
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<LegacyEditorialReviewEvidence>(b =>
        {
            b.ToTable("LegacyReviewEvidence", "content");
            b.HasKey(e => e.CourseVersionId);
            b.Property(e => e.CourseVersionId).ValueGeneratedNever();
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(e => e.ReviewNote).HasMaxLength(2000);
            b.HasOne<CourseVersion>()
                .WithOne()
                .HasForeignKey<LegacyEditorialReviewEvidence>(e =>
                    e.CourseVersionId
                )
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EditorialReviewSubmission>(b =>
        {
            b.ToTable("ReviewSubmissionAudits", "content");
            b.HasKey(a => a.ReviewRequestId);
            b.Property(a => a.ReviewRequestId).ValueGeneratedNever();
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(a => a.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
