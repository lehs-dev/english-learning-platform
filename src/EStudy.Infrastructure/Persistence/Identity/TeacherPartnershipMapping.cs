using EStudy.Domain.Identity;
using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherPartnershipMapping
{
    internal static void ConfigureTeacherPartnership(this ModelBuilder model)
    {
        model
            .Entity<TeacherAccountLink>()
            .HasAlternateKey(x => new { x.LearnerId, x.TeacherId });
        model.Entity<TeacherDecisionReceipt>(b =>
        {
            b.ToTable("TeacherDecisionReceipts", "identity", t =>
                t.HasCheckConstraint(
                    "CK_TeacherDecisionReceipts_Revision",
                    "[ExpectedRevision] <> [Revision]"
                )
            );
            b.HasKey(x => x.ApplicationId);
            b.Property(x => x.ApplicationId).ValueGeneratedNever();
            b.HasIndex(x => x.RequestId).IsUnique();
            b.HasIndex(x => x.TeacherId)
                .IsUnique()
                .HasFilter("[TeacherId] IS NOT NULL");
            b.HasOne<TeacherApplication>()
                .WithOne()
                .HasForeignKey<TeacherDecisionReceipt>(x => x.ApplicationId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<TeacherActivationGrant>(b =>
        {
            b.ToTable("TeacherActivationGrants", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_TeacherActivationGrants_Expiry",
                    "[ExpiresAt] = DATEADD(hour,72,[IssuedAt])"
                );
                t.HasCheckConstraint(
                    "CK_TeacherActivationGrants_Terminal",
                    "(([ConsumedAt] IS NULL AND [ConsumedRequestId] IS NULL) OR ([ConsumedAt] IS NOT NULL AND [ConsumedRequestId] IS NOT NULL AND [ConsumedAt] >= [IssuedAt] AND [ConsumedAt] < [ExpiresAt] AND [RevokedAt] IS NULL)) AND ([RevokedAt] IS NULL OR [RevokedAt] >= [IssuedAt])"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Reason).HasMaxLength(1000);
            b.HasIndex(x => x.TeacherId)
                .IsUnique()
                .HasFilter("[ConsumedAt] IS NULL AND [RevokedAt] IS NULL");
            b.HasIndex(x => x.ConsumedRequestId)
                .IsUnique()
                .HasFilter("[ConsumedRequestId] IS NOT NULL");
            b.HasOne<TeacherAccountLink>()
                .WithMany()
                .HasForeignKey(x => new { x.LearnerId, x.TeacherId })
                .HasPrincipalKey(x => new { x.LearnerId, x.TeacherId })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.IssuedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<TeacherPartnershipNotice>(b =>
        {
            b.ToTable("TeacherPartnershipNotices", "identity", t =>
                t.HasCheckConstraint(
                    "CK_TeacherPartnershipNotices_Kind",
                    "[Kind] IN ('Rejected','Approved','Reissued','Activated')"
                )
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Kind).HasMaxLength(16);
            b.HasIndex(x => new
            {
                x.LearnerId,
                x.OccurredAt,
                x.Id,
            });
            b.HasOne<TeacherApplication>()
                .WithMany()
                .HasForeignKey(x => new { x.ApplicationId, x.LearnerId })
                .HasPrincipalKey(x => new { x.Id, x.ApplicantLearnerId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
