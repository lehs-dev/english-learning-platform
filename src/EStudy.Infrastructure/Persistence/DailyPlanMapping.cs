using EStudy.Domain.Engagement;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class DailyPlanMapping
{
    internal static void ConfigureDailyPlans(this ModelBuilder builder)
    {
        builder.Entity<DailyPlanRow>(b =>
        {
            b.ToTable("DailyPlans", "engagement", t =>
            {
                t.HasCheckConstraint(
                    "CK_DailyPlans_Window",
                    "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET,[StartUtc])=0 AND DATEPART(TZOFFSET,[EndUtc])=0"
                );
                t.HasCheckConstraint(
                    "CK_DailyPlans_Goal",
                    "[GoalMinutes] BETWEEN 5 AND 180"
                );
                t.HasCheckConstraint(
                    "CK_DailyPlans_State",
                    "ISJSON([StateJson]) = 1"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasAlternateKey(x => new { x.Id, x.LearnerId });
            b.HasIndex(x => new { x.LearnerId, x.Date }).IsUnique();
            b.HasIndex(x => x.StudyDayId).IsUnique();
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.Property(x => x.TimeZoneId).HasMaxLength(128);
            b.Property(x => x.PlannerVersion).HasMaxLength(32);
            b.Property(x => x.DurationVersion).HasMaxLength(32);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<StudyDay>()
                .WithMany()
                .HasForeignKey(x => x.StudyDayId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<DailyPlanReceipt>(b =>
        {
            b.ToTable("DailyPlanReceipts", "engagement");
            b.HasKey(x => new { x.LearnerId, x.RequestId });
            b.HasOne<DailyPlanRow>()
                .WithMany()
                .HasForeignKey(x => new { x.PlanId, x.LearnerId })
                .HasPrincipalKey(x => new { x.Id, x.LearnerId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
