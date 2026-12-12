using EStudy.Domain.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherApplicationMapping
{
    internal static void ConfigureTeacherApplications(this ModelBuilder model)
    {
        model.Entity<TeacherApplication>(b =>
        {
            b.ToTable("TeacherApplications", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_TeacherApplications_Status",
                    "([Status] = 'Pending' AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL AND [DecisionReason] IS NULL) OR ([Status] = 'Rejected' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL AND LEN([DecisionReason]) > 0 AND [DecisionReason] IS NOT NULL) OR ([Status] = 'Approved' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL AND [DecisionReason] IS NULL)"
                );
                t.HasCheckConstraint(
                    "CK_TeacherApplications_Decision",
                    "[DecidedBy] IS NULL OR ([DecidedBy] <> [ApplicantLearnerId] AND [DecidedAt] >= [SubmittedAt])"
                );
                t.HasCheckConstraint(
                    "CK_TeacherApplications_Lineage",
                    "[PreviousApplicationId] IS NULL OR [PreviousApplicationId] <> [Id]"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasAlternateKey(x => new { x.Id, x.ApplicantLearnerId });
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            b.Property(x => x.Rev).IsConcurrencyToken();
            b.Property(x => x.DecisionReason).HasMaxLength(2000);
            b.HasIndex(x => x.ApplicantLearnerId)
                .IsUnique()
                .HasFilter("[Status] = 'Pending'");
            b.HasIndex(x => new
                {
                    x.ApplicantLearnerId,
                    x.PreviousApplicationId,
                })
                .IsUnique()
                .HasFilter("[PreviousApplicationId] IS NOT NULL");
            b.HasIndex(
                    x => new { x.ApplicantLearnerId, x.PreviousApplicationId },
                    "IX_TeacherApplications_OneRoot"
                )
                .IsUnique()
                .HasFilter("[PreviousApplicationId] IS NULL");
            b.HasIndex(x => new
            {
                x.Status,
                x.SubmittedAt,
                x.Id,
            });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ApplicantLearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.DecidedBy)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<TeacherApplication>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.PreviousApplicationId,
                    x.ApplicantLearnerId,
                })
                .HasPrincipalKey(x => new { x.Id, x.ApplicantLearnerId })
                .OnDelete(DeleteBehavior.Restrict);
            b.OwnsOne(
                x => x.Form,
                form =>
                {
                    form.Property(x => x.FullName)
                        .HasColumnName("FullName")
                        .HasMaxLength(TeacherApplicationForm.FullNameMaxLength)
                        .IsRequired();
                    form.Property(x => x.Bio)
                        .HasColumnName("Bio")
                        .HasMaxLength(TeacherApplicationForm.DetailMaxLength)
                        .IsRequired();
                    form.Property(x => x.TeachingExperience)
                        .HasColumnName("TeachingExperience")
                        .HasMaxLength(TeacherApplicationForm.DetailMaxLength)
                        .IsRequired();
                    form.Property(x => x.Motivation)
                        .HasColumnName("Motivation")
                        .HasMaxLength(TeacherApplicationForm.DetailMaxLength)
                        .IsRequired();
                    form.Property(x => x.QualificationSummary)
                        .HasColumnName("QualificationSummary")
                        .HasMaxLength(TeacherApplicationForm.DetailMaxLength)
                        .IsRequired();
                }
            );
            b.Navigation(x => x.Form).IsRequired();
        });
    }
}
