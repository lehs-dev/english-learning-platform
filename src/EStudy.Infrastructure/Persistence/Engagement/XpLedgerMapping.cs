using EStudy.Domain.Engagement;
using EStudy.Domain.Learning;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class XpLedgerMapping
{
    public static void ConfigureXpLedger(this ModelBuilder builder)
    {
        builder.Entity<XpLedgerEntry>(b =>
        {
            b.ToTable("XpLedger", "engagement", table =>
            {
                table.HasCheckConstraint(
                    "CK_XpLedger_Source",
                    """
                    (
                        (([Kind] = 'LessonCompleted' AND [Delta] = 20 OR [Kind] = 'LessonPerfect' AND [Delta] = 10
                            OR [Kind] = 'SectionCompleted' AND [Delta] = 50)
                            AND [SessionId] IS NOT NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)
                        OR ([Kind] = 'DueReview' AND [Delta] = 2 AND [SessionId] IS NULL AND [ReviewLogId] IS NOT NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)
                        OR (([Kind] = 'SelfStudyCompleted' AND [Delta] = 20 OR [Kind] = 'SelfStudyReview' AND [Delta] = 2)
                            AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NOT NULL)
                        OR ([Kind] = 'DailyGoal' AND [Delta] = 15 AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NOT NULL AND [AcademicSessionId] IS NULL)
                    )
                    AND [OriginalGrantId] IS NULL AND [OriginalGrantDelta] IS NULL AND [ModeratedBy] IS NULL
                    AND [ModerationRequestId] IS NULL AND [ModerationReason] IS NULL AND [RecordedAt] IS NULL
                    OR ([Kind] = 'Reversal' AND [OriginalGrantId] IS NOT NULL AND [OriginalGrantId] <> [Id]
                        AND [OriginalGrantDelta] IS NOT NULL AND [OriginalGrantDelta] > 0 AND [Delta] = -[OriginalGrantDelta]
                        AND [ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL
                        AND [ModerationReason] IS NOT NULL AND LEN(LTRIM(RTRIM([ModerationReason]))) BETWEEN 1 AND 1000
                        AND [RecordedAt] IS NOT NULL AND [RecordedAt] >= [OccurredAt] AND DATEPART(TZOFFSET,[RecordedAt]) = 0
                        AND [SessionId] IS NULL AND [ReviewLogId] IS NULL AND [StudyDayId] IS NULL AND [AcademicSessionId] IS NULL)
                    """
                );
                table.HasCheckConstraint(
                    "CK_XpLedger_Utc",
                    "DATEPART(TZOFFSET, [OccurredAt]) = 0"
                );
            });
            b.HasKey(entry => entry.Id);
            b.Property(entry => entry.Id).ValueGeneratedNever();
            b.Property(entry => entry.Kind)
                .HasConversion<string>()
                .HasMaxLength(32);
            b.Property(entry => entry.SourceKey)
                .HasMaxLength(80)
                .UseCollation("Latin1_General_100_BIN2");
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(entry => entry.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<SessionCompletion>()
                .WithMany()
                .HasForeignKey(entry => entry.SessionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<VocabularyReviewLog>()
                .WithMany()
                .HasForeignKey(entry => entry.ReviewLogId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<StudyDay>()
                .WithMany()
                .HasForeignKey(entry => new
                {
                    entry.LearnerId,
                    entry.StudyDayId,
                })
                .HasPrincipalKey(day => new { day.LearnerId, day.Id })
                .OnDelete(DeleteBehavior.Restrict);
            // Composite reference enforces original owner, positive amount and earning period in SQL.
            b.HasAlternateKey(entry => new
            {
                entry.Id,
                entry.LearnerId,
                entry.Delta,
                entry.OccurredAt,
            });
            b.HasOne<XpLedgerEntry>()
                .WithMany()
                .HasForeignKey(entry => new
                {
                    entry.OriginalGrantId,
                    entry.LearnerId,
                    entry.OriginalGrantDelta,
                    entry.OccurredAt,
                })
                .HasPrincipalKey(entry => new
                {
                    entry.Id,
                    entry.LearnerId,
                    entry.Delta,
                    entry.OccurredAt,
                })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(entry => entry.ModeratedBy)
                .OnDelete(DeleteBehavior.Restrict);
            b.Property(entry => entry.ModerationReason).HasMaxLength(1000);
            b.HasIndex(entry => entry.OriginalGrantId)
                .IsUnique()
                .HasFilter("[OriginalGrantId] IS NOT NULL");
            b.HasIndex(entry => new
                {
                    entry.ModeratedBy,
                    entry.ModerationRequestId,
                })
                .IsUnique()
                .HasFilter(
                    "[ModeratedBy] IS NOT NULL AND [ModerationRequestId] IS NOT NULL"
                );
            b.HasIndex(entry => new { entry.LearnerId, entry.SourceKey })
                .IsUnique();
            b.HasIndex(entry => new { entry.OccurredAt, entry.Id });
        });
    }
}
