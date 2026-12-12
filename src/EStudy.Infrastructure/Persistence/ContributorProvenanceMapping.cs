using EStudy.Domain.Content;
using EStudy.Domain.Identity;
using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class ContributorProvenanceMapping
{
    internal static void ConfigureContributorProvenance(this ModelBuilder model)
    {
        model
            .Entity<AccountState>()
            .HasAlternateKey(x => new { x.UserId, x.AccountKind });
        model.Entity<TeacherAccountLink>(b =>
        {
            b.ToTable("TeacherAccountLinks", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_TeacherAccountLinks_Kind",
                    "[LearnerId] <> [TeacherId] AND [LearnerKind] = 'Learner' AND [TeacherKind] = 'Teacher'"
                );
                t.HasCheckConstraint(
                    "CK_TeacherAccountLinks_Utc",
                    "DATEPART(TZOFFSET,[CreatedAt]) = 0"
                );
            });
            b.HasKey(x => x.LearnerId);
            b.Property(x => x.LearnerId).ValueGeneratedNever();
            b.Property(x => x.LearnerKind).HasMaxLength(16);
            b.Property(x => x.TeacherKind).HasMaxLength(16);
            b.HasIndex(x => x.TeacherId).IsUnique();
            b.HasOne<AccountState>()
                .WithMany()
                .HasForeignKey(x => new { x.LearnerId, x.LearnerKind })
                .HasPrincipalKey(x => new { x.UserId, x.AccountKind })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<AccountState>()
                .WithMany()
                .HasForeignKey(x => new { x.TeacherId, x.TeacherKind })
                .HasPrincipalKey(x => new { x.UserId, x.AccountKind })
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<CourseVersion>(b =>
        {
            b.Property(x => x.ContributorProvenanceComplete);
            b.HasMany(x => x.Contributors)
                .WithOne()
                .HasForeignKey(x => x.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Navigation(x => x.Contributors)
                .HasField("_contributors")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        model.Entity<CourseContributor>(b =>
        {
            b.ToTable("CourseContributors", "content");
            b.HasKey(x => new { x.CourseVersionId, x.UserId });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(x => x.OriginVersionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
