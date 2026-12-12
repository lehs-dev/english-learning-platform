using EStudy.Domain.Media;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.QuestionBank;

internal static class QuestionBankEntityConfiguration
{
    public static void ConfigureQuestionBank(this ModelBuilder builder) =>
        builder.Entity<QuestionBankRow>(b =>
        {
            b.ToTable("TeacherQuestions", "academic", t =>
                t.HasCheckConstraint(
                    "CK_TeacherQuestions_CorrectIndex",
                    "[CorrectIndex] BETWEEN 0 AND 7"
                )
            );
            b.Property(row => row.Id).ValueGeneratedNever();
            b.Property(row => row.Prompt).HasMaxLength(2000);
            b.Property(row => row.Topic).HasMaxLength(80);
            b.Property(row => row.Level).HasMaxLength(2);
            b.Property(row => row.Skill).HasMaxLength(20);
            b.Property(row => row.Explanation).HasMaxLength(2000);
            b.Property(row => row.Passage).HasMaxLength(4000);
            b.Property(row => row.Revision).IsConcurrencyToken();
            b.HasIndex(row => new
            {
                row.TeacherId,
                row.ArchivedAt,
                row.UpdatedAt,
            });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(row => row.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MediaAsset>()
                .WithMany()
                .HasForeignKey(row => row.AudioAssetId)
                .OnDelete(DeleteBehavior.Restrict);
        });
}
