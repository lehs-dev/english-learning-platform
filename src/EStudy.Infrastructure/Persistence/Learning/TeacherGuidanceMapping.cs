using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Domain.Learning;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherGuidanceMapping
{
    internal static void ConfigureTeacherGuidance(this ModelBuilder model)
    {
        model
            .Entity<Enrollment>()
            .HasAlternateKey(e => new
            {
                e.Id,
                e.UserId,
                e.CourseVersionId,
            });
        model.Entity<TeacherOffering>(b =>
        {
            b.ToTable("TeacherOfferings", "learning", t =>
                t.HasCheckConstraint(
                    "CK_TeacherOfferings_Capacity",
                    "[Capacity] IS NULL OR [Capacity]>0"
                )
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasAlternateKey(x => new { x.Id, x.TeacherId });
            b.HasIndex(x => new { x.TeacherId, x.CourseId }).IsUnique();
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.HasOne<TeacherAccountLink>()
                .WithMany()
                .HasForeignKey(x => x.TeacherId)
                .HasPrincipalKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<LearningRelationship>(b =>
        {
            b.ToTable("LearningRelationships", "learning", t =>
            {
                t.HasCheckConstraint(
                    "CK_LearningRelationships_Consent",
                    "[TeacherId]<>[LearnerId] AND [SharingPolicyVersion]='guided/1' AND [ConsentedAt]=[ActivatedAt] AND [TeacherEpochAtActivation]>=0 AND [LearnerEpochAtActivation]>=0 AND LEN([Alias]) BETWEEN 1 AND 80"
                );
                t.HasCheckConstraint(
                    "CK_LearningRelationships_Transfer",
                    "([TransferFromRelationshipId] IS NULL AND [TransferFromRevision] IS NULL) OR ([TransferFromRelationshipId] IS NOT NULL AND [TransferFromRevision] IS NOT NULL AND [TransferFromRelationshipId]<>[Id])"
                );
                t.HasCheckConstraint(
                    "CK_LearningRelationships_End",
                    "([EndedAt] IS NULL AND [EndedBy] IS NULL AND [EndReason] IS NULL AND [EndKind] IS NULL) OR ([EndedAt]>=[ActivatedAt] AND (([EndKind]='Revoked' AND [EndedBy] IS NULL AND [EndReason] IS NOT NULL) OR ([EndKind]='LearnerEnded' AND [EndedBy]=[LearnerId]) OR ([EndKind]='TeacherEnded' AND [EndedBy]=[TeacherId] AND [EndReason] IS NOT NULL)))"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.Property(x => x.Alias).HasMaxLength(80);
            b.Property(x => x.TeacherDisplayName).HasMaxLength(160);
            b.Property(x => x.SharingPolicyVersion).HasMaxLength(32);
            b.Property(x => x.EndReason).HasMaxLength(1000);
            b.Property(x => x.EndKind).HasMaxLength(16);
            b.HasAlternateKey(x => new { x.Id, x.EnrollmentId });
            b.HasOne<LearningRelationship>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.TransferFromRelationshipId,
                    x.EnrollmentId,
                })
                .HasPrincipalKey(x => new { x.Id, x.EnrollmentId })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => x.TransferFromRelationshipId)
                .IsUnique()
                .HasFilter("[TransferFromRelationshipId] IS NOT NULL");
            b.HasIndex(x => x.JoinRequestId).IsUnique();
            b.HasIndex(x => x.EnrollmentId)
                .IsUnique()
                .HasFilter("[EndedAt] IS NULL");
            b.HasIndex(x => new { x.OfferingId, x.EndedAt });
            b.HasIndex(x => new
            {
                x.TeacherId,
                x.EndedAt,
                x.ActivatedAt,
                x.Id,
            });
            b.HasIndex(x => new
            {
                x.LearnerId,
                x.ActivatedAt,
                x.Id,
            });
            b.HasOne<TeacherOffering>()
                .WithMany()
                .HasForeignKey(x => new { x.OfferingId, x.TeacherId })
                .HasPrincipalKey(x => new { x.Id, x.TeacherId })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Enrollment>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.EnrollmentId,
                    x.LearnerId,
                    x.CourseVersionId,
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.UserId,
                    x.CourseVersionId,
                })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(x => x.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.EndedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
