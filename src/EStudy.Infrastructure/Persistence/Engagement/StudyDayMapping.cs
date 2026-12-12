using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class StudyDayMapping
{
    public static void ConfigureStudyDays(this ModelBuilder builder)
    {
        builder.Entity<StudyDay>(b =>
        {
            b.ToTable("StudyDays", "engagement", table =>
            {
                table.HasCheckConstraint(
                    "CK_StudyDays_CheckIn",
                    "[CheckedInAt] IS NULL OR ([CheckedInAt] >= [StartUtc] AND [CheckedInAt] < [EndUtc] AND DATEPART(TZOFFSET, [CheckedInAt]) = 0)"
                );
                table.HasCheckConstraint(
                    "CK_StudyDays_Window",
                    "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0"
                );
                table.HasCheckConstraint(
                    "CK_StudyDays_Goal",
                    """
                    [GoalMinutes] BETWEEN 5 AND 180 AND [ActiveTicks] >= 0 AND
                    (([GoalReachedAt] IS NULL AND [ActiveTicks] < CAST([GoalMinutes] AS bigint) * 600000000) OR
                    ([GoalReachedAt] IS NOT NULL AND DATEPART(TZOFFSET, [GoalReachedAt]) = 0
                        AND [ActiveTicks] >= CAST([GoalMinutes] AS bigint) * 600000000))
                    """
                );
                table.HasCheckConstraint(
                    "CK_StudyDays_Qualification",
                    """
                    ([QualifiedAt] IS NULL AND [QualifyingSessionId] IS NULL AND [QualifyingReviewLogId] IS NULL)
                    OR ([QualifiedAt] IS NOT NULL AND [QualifiedAt] >= [StartUtc] AND [QualifiedAt] < [EndUtc]
                        AND DATEPART(TZOFFSET, [QualifiedAt]) = 0 AND
                        (([QualifyingSessionId] IS NULL AND [QualifyingReviewLogId] IS NOT NULL) OR
                        ([QualifyingSessionId] IS NOT NULL AND [QualifyingReviewLogId] IS NULL)))
                    """
                );
            });
            b.Ignore(day => day.Window);
            b.HasKey(day => day.Id);
            b.Property(day => day.Id).ValueGeneratedNever();
            b.Property(day => day.TimeZoneId).HasMaxLength(128).IsRequired();
            b.HasIndex(day => new { day.LearnerId, day.Date }).IsUnique();
            b.HasIndex(day => new { day.LearnerId, day.EndUtc });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(day => day.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<SessionCompletion>()
                .WithMany()
                .HasForeignKey(day => day.QualifyingSessionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<VocabularyReviewLog>()
                .WithMany()
                .HasForeignKey(day => day.QualifyingReviewLogId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasMany(day => day.Intervals)
                .WithOne()
                .HasForeignKey(interval => interval.StudyDayId);
            b.Navigation(day => day.Intervals).HasField("_intervals");
        });
        builder.Entity<SessionStudyObservation>(b =>
        {
            b.ToTable("SessionStudyObservations", "engagement", table =>
                table.HasCheckConstraint(
                    "CK_SessionStudyObservations_Range",
                    "[StartUtc] < [EndUtc] AND [EndUtc] <= [ObservedAt] AND [EndUtc] <= DATEADD(second, 120, [StartUtc]) AND "
                        + "DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0 AND DATEPART(TZOFFSET, [ObservedAt]) = 0"
                )
            );
            b.HasKey(x => new { x.SessionId, x.Revision });
            b.HasOne<Session>()
                .WithMany()
                .HasForeignKey(x => x.SessionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<StudyDayInterval>(b =>
        {
            b.ToTable("StudyDayIntervals", "engagement", table =>
                table.HasCheckConstraint(
                    "CK_StudyDayIntervals_Range",
                    "[StartUtc] < [EndUtc] AND DATEPART(TZOFFSET, [StartUtc]) = 0 AND DATEPART(TZOFFSET, [EndUtc]) = 0"
                )
            );
            b.HasKey(interval => interval.Id);
            b.Property(interval => interval.Id).ValueGeneratedNever();
        });
    }
}
