using EStudy.Domain.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherAnalyticsMapping
{
    internal static void ConfigureTeacherAnalytics(this ModelBuilder model)
    {
        model.Entity<TeacherAnalyticsSeal>(b =>
        {
            b.ToTable("TeacherAnalyticsSeals", "content", t =>
            {
                t.HasCheckConstraint(
                    "CK_TeacherAnalyticsSeals_Rates",
                    "([CompletionRatePercent] IS NULL AND [ErrorRatePercent] IS NULL) OR ([CompletionRatePercent] IS NOT NULL AND [ErrorRatePercent] IS NOT NULL AND [CompletionRatePercent] BETWEEN 0 AND 100 AND [ErrorRatePercent] BETWEEN 0 AND 100)"
                );
                t.HasCheckConstraint(
                    "CK_TeacherAnalyticsSeals_ClosedMonth",
                    "DATEPART(TZOFFSET,[PeriodStartUtc])=0 AND DAY([PeriodStartUtc])=1 AND CONVERT(time,[PeriodStartUtc])='00:00:00' AND [SealedAt]>=DATEADD(month,1,[PeriodStartUtc])"
                );
            });
            b.HasKey(x => new { x.CourseVersionId, x.PeriodStartUtc });
            b.Property(x => x.CompletionRatePercent).HasPrecision(5, 2);
            b.Property(x => x.ErrorRatePercent).HasPrecision(5, 2);
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(x => x.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.SealedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
