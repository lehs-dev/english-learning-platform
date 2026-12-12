using EStudy.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherPublicProfileMapping
{
    internal static void ConfigureTeacherPublicProfiles(this ModelBuilder model)
    {
        model.Entity<TeacherProfileAvatar>(b =>
        {
            b.ToTable("TeacherProfileAvatars", "identity");
            b.Property(x => x.Id).ValueGeneratedNever();
        });
        model.Entity<TeacherPublicProfile>(b =>
        {
            b.ToTable("TeacherPublicProfiles", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_TeacherPublicProfiles_Status",
                    "[Status] IN ('Draft','Pending','Approved','Rejected','Returned')"
                );
                t.HasCheckConstraint(
                    "CK_TeacherPublicProfiles_Visible",
                    "[VisibleEpoch] IS NULL OR ([VisibleEpoch]>=0 AND [ApprovedSnapshotId] IS NOT NULL)"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasIndex(x => x.TeacherId).IsUnique();
            b.HasIndex(x => new
            {
                x.Status,
                x.SubmittedAt,
                x.Id,
            });
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            b.Property(x => x.DisplayName).HasMaxLength(160);
            b.Property(x => x.Introduction).HasMaxLength(2000);
            b.Property(x => x.Specialties).HasMaxLength(500);
            b.Property(x => x.Experience).HasMaxLength(2000);
            b.Property(x => x.Qualifications).HasMaxLength(1000);
            b.Property(x => x.Levels).HasMaxLength(19);
            b.Property(x => x.ReviewReason).HasMaxLength(1000);
            b.HasOne<TeacherAccountLink>()
                .WithMany()
                .HasForeignKey(x => x.TeacherId)
                .HasPrincipalKey(x => x.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<TeacherProfileSnapshot>()
                .WithMany()
                .HasForeignKey(x => new { x.Id, x.ApprovedSnapshotId })
                .HasPrincipalKey(x => new { x.ProfileId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<TeacherProfileAvatar>()
                .WithMany()
                .HasForeignKey(x => x.AvatarId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<TeacherProfileSnapshot>(b =>
        {
            b.ToTable("TeacherProfileSnapshots", "identity", t =>
                t.HasCheckConstraint(
                    "CK_TeacherProfileSnapshots_Outcome",
                    "[Outcome] IN ('Approved','Rejected','Returned')"
                )
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasAlternateKey(x => new { x.ProfileId, x.Id });
            b.HasIndex(x => new { x.ProfileId, x.SubmittedRevision })
                .IsUnique();
            b.Property(x => x.Outcome).HasConversion<string>().HasMaxLength(16);
            b.Property(x => x.DisplayName).HasMaxLength(160);
            b.Property(x => x.Introduction).HasMaxLength(2000);
            b.Property(x => x.Specialties).HasMaxLength(500);
            b.Property(x => x.Experience).HasMaxLength(2000);
            b.Property(x => x.Qualifications).HasMaxLength(1000);
            b.Property(x => x.Levels).HasMaxLength(19);
            b.Property(x => x.Reason).HasMaxLength(1000);
            b.HasOne<TeacherPublicProfile>()
                .WithMany()
                .HasForeignKey(x => x.ProfileId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ReviewerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<TeacherProfileAvatar>()
                .WithMany()
                .HasForeignKey(x => x.AvatarId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
