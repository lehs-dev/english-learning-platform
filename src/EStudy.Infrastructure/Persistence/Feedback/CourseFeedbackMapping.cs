using EStudy.Domain.Content;
using EStudy.Domain.Feedback;
using EStudy.Domain.Learning;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class CourseFeedbackMapping
{
    internal static void ConfigureCourseFeedback(this ModelBuilder model)
    {
        model
            .Entity<LearningRelationship>()
            .HasAlternateKey(x => new { x.Id, x.CourseVersionId });
        model.Entity<LearnerCourseReview>(b =>
        {
            b.ToTable("CourseReviews", "governance", t =>
            {
                t.HasCheckConstraint(
                    "CK_CourseReviews_Rating",
                    "[Rating] BETWEEN 1 AND 5"
                );
                t.HasCheckConstraint(
                    "CK_CourseReviews_Body",
                    "[Body] IS NULL OR LEN([Body]) BETWEEN 1 AND 2000"
                );
                t.HasCheckConstraint(
                    "CK_CourseReviews_Time",
                    "[UpdatedAt]>=[CreatedAt]"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.Property(x => x.Body).HasMaxLength(2000);
            b.HasIndex(x => new { x.UserId, x.CourseId }).IsUnique();
            b.HasIndex(x => new { x.CourseId, x.Rating });
            b.HasAlternateKey(x => new
            {
                x.Id,
                x.UserId,
                x.CourseId,
            });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            // Stable logical ID plus real version provenance. No fabricated Course row.
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(x => new { x.CourseId, x.IntakeVersionId })
                .HasPrincipalKey(v => new { v.CourseId, v.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<CourseRatingReceipt>(b =>
        {
            b.ToTable("CourseReviewReceipts", "governance");
            b.HasKey(x => new { x.UserId, x.RequestKey });
            b.Property(x => x.PayloadHash).HasMaxLength(64).IsFixedLength();
            b.HasIndex(x => new { x.UserId, x.CreatedAt });
            b.HasOne<LearnerCourseReview>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.ReviewId,
                    x.UserId,
                    x.CourseId,
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.UserId,
                    x.CourseId,
                })
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ReportCase>(b =>
        {
            b.ToTable("Reports", "governance", t =>
            {
                t.HasCheckConstraint(
                    "CK_Reports_Target",
                    "([Kind]='Course' AND [RelationshipId] IS NULL) OR ([Kind]='GuidedRelationship' AND [RelationshipId] IS NOT NULL)"
                );
                t.HasCheckConstraint(
                    "CK_Reports_State",
                    "([Stage]='Open' AND [AssigneeId] IS NULL AND [InvestigatedAt] IS NULL AND [ResolvedAt] IS NULL AND [DecisionReason] IS NULL AND [Outcome] IS NULL) OR ([Stage]='Assigned' AND [AssigneeId] IS NOT NULL AND [ResolvedAt] IS NULL AND [DecisionReason] IS NULL AND [Outcome] IS NULL) OR ([Stage] IN ('Resolved','Dismissed') AND [AssigneeId] IS NOT NULL AND [ResolvedAt] IS NOT NULL AND [ResolvedAt]>=[CreatedAt] AND [DecisionReason] IS NOT NULL AND [Outcome] IS NOT NULL AND LEN([DecisionReason]) BETWEEN 1 AND 2000 AND LEN([Outcome]) BETWEEN 1 AND 2000)"
                );
                t.HasCheckConstraint(
                    "CK_Reports_Reason",
                    "LEN([Reason]) BETWEEN 1 AND 2000"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Kind).HasConversion<string>().HasMaxLength(32);
            b.Property(x => x.Stage).HasConversion<string>().HasMaxLength(16);
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.Property(x => x.PayloadHash).HasMaxLength(64).IsFixedLength();
            b.Property(x => x.Reason).HasMaxLength(2000);
            b.Property(x => x.DecisionReason).HasMaxLength(2000);
            b.Property(x => x.Outcome).HasMaxLength(2000);
            b.HasIndex(x => new { x.ReporterId, x.RequestKey }).IsUnique();
            b.HasIndex(x => new { x.ReporterId, x.CreatedAt });
            b.HasIndex(x => new
            {
                x.CourseId,
                x.Stage,
                x.CreatedAt,
                x.Id,
            });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.AssigneeId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(x => new { x.CourseId, x.TargetVersionId })
                .HasPrincipalKey(v => new { v.CourseId, v.Id })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<LearningRelationship>()
                .WithMany()
                .HasForeignKey(x => new { x.RelationshipId, x.TargetVersionId })
                .HasPrincipalKey(x => new { x.Id, x.CourseVersionId })
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ReportModeratorScope>(b =>
        {
            b.ToTable("ReportModeratorScopes", "governance");
            b.HasKey(x => new { x.ModeratorId, x.CourseId });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ModeratorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.GrantedBy)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(x => new { x.CourseId, x.AnchorVersionId })
                .HasPrincipalKey(v => new { v.CourseId, v.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<ReportMutationReceipt>(b =>
        {
            b.ToTable("ReportMutationReceipts", "governance");
            b.HasKey(x => new { x.ActorId, x.RequestKey });
            b.Property(x => x.PayloadHash).HasMaxLength(64).IsFixedLength();
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<ReportCase>()
                .WithMany()
                .HasForeignKey(x => x.ReportId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
