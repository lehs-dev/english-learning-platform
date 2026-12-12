using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class SessionMapping
{
    internal static void ConfigureEnrollments(this ModelBuilder builder)
    {
        // The alternate key lets sessions reference the pinned version.
        builder.Entity<Enrollment>(b =>
        {
            b.ToTable("Enrollments", "learning", t =>
                t.HasCheckConstraint(
                    "CK_Enrollments_Status",
                    "[Status] IN ('Active', 'Withdrawn', 'Completed')"
                )
            );
            b.HasKey(e => e.Id);
            b.HasAlternateKey(e => new { e.Id, e.CourseVersionId });
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(e => e.Revision).IsConcurrencyToken();
            b.HasOne<CourseVersion>()
                .WithMany()
                .HasForeignKey(e => e.CourseVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Property(e => e.Source).HasConversion<string>().HasMaxLength(24);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(e => new { e.UserId, e.CourseVersionId }).IsUnique();
            b.HasIndex(e => new
            {
                e.UserId,
                e.Status,
                e.EnrolledAt,
            });
        });
    }

    internal static void ConfigureSessions(this ModelBuilder builder)
    {
        builder.Entity<Session>(b =>
        {
            b.ToTable("Sessions", "learning", t =>
            {
                t.HasCheckConstraint("CK_Sessions_Cursor", "[Cursor] >= 0");
                t.HasCheckConstraint(
                    "CK_Sessions_Status",
                    "[Status] IN ('Active', 'Paused', 'Completed', 'Abandoned')"
                );
                t.HasCheckConstraint(
                    "CK_Sessions_Threshold",
                    "[EffectivePassThreshold] >= 0 AND [EffectivePassThreshold] <= 100"
                );
                t.HasCheckConstraint(
                    "CK_Sessions_ThresholdSource",
                    "[ThresholdSource] IN ('Global', 'Course', 'Lesson')"
                );
            });
            b.HasKey(s => s.Id);
            b.Property(s => s.EffectivePassThreshold).HasPrecision(9, 6);
            b.HasOne<ScoringPolicyVersion>()
                .WithMany()
                .HasForeignKey(s => s.ScorePolicyId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasAlternateKey(s => new
            {
                s.Id,
                s.CourseVersionId,
                s.LessonId,
            });
            b.HasAlternateKey(s => new
            {
                s.Id,
                s.EnrollmentId,
                s.LessonId,
            });
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.Mode).HasConversion<string>().HasMaxLength(16);
            b.Property(s => s.Status).HasConversion<string>().HasMaxLength(32);
            b.Property(s => s.ThresholdSource)
                .HasConversion<string>()
                .HasMaxLength(16);
            b.Property(s => s.LessonTitle).IsRequired().HasMaxLength(160);
            b.Property(s => s.LessonInstruction)
                .IsRequired()
                .HasMaxLength(4000);
            b.Property(s => s.AttemptSelection).HasMaxLength(32);
            b.HasMany(s => s.Activities)
                .WithOne()
                .HasForeignKey(a => a.SessionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Navigation(s => s.Activities)
                .HasField("_activities")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(s => s.AnswerSubmissions)
                .WithOne()
                .HasForeignKey(a => a.SessionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Navigation(s => s.AnswerSubmissions)
                .HasField("_answerSubmissions")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            b.HasMany(s => s.Assistance)
                .WithOne()
                .HasForeignKey(a => a.SessionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Navigation(s => s.Assistance)
                .HasField("_assistance")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
            b.Ignore(s => s.IsPerfect);
            b.HasOne(s => s.Completion)
                .WithOne()
                .HasForeignKey<SessionCompletion>(c => c.SessionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.Property(s => s.StartRequestKey).IsRequired().HasMaxLength(64);
            b.Property(s => s.StartPayloadHash).IsRequired().HasMaxLength(64);
            b.Property(s => s.Revision).IsConcurrencyToken();
            b.HasOne<Enrollment>()
                .WithMany()
                .HasForeignKey(s => new { s.EnrollmentId, s.CourseVersionId })
                .HasPrincipalKey(e => new { e.Id, e.CourseVersionId })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Lesson>()
                .WithMany()
                .HasForeignKey(s => new { s.CourseVersionId, s.LessonId })
                .HasPrincipalKey("CourseVersionId", nameof(Lesson.Id))
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(s => new { s.EnrollmentId, s.StartRequestKey })
                .IsUnique();
            b.HasIndex(s => new { s.EnrollmentId, s.LessonId })
                .IsUnique()
                .HasFilter("[EndedAt] IS NULL");
            b.HasIndex(s => new
            {
                s.Status,
                s.LastActivityAt,
                s.Id,
            });
            b.HasIndex(s => new
            {
                s.EnrollmentId,
                s.LessonId,
                s.Status,
                s.UpdatedAt,
                s.Id,
            });
        });
    }

    internal static void ConfigureSessionActivities(this ModelBuilder builder)
    {
        builder.Entity<SessionActivity>(b =>
        {
            b.ToTable("SessionActivities", "learning", t =>
            {
                t.HasCheckConstraint(
                    "CK_SessionActivities_Position",
                    "[Position] >= 1"
                );
                t.HasCheckConstraint(
                    "CK_SessionActivities_Type",
                    "[Type] IN ('Instruction', 'Exercise')"
                );
                t.HasCheckConstraint(
                    "CK_SessionActivities_Hint",
                    "[Hint] IS NULL OR [Type] = 'Exercise'"
                );
                t.HasCheckConstraint(
                    "CK_SessionActivities_Exercise",
                    "([Type] = 'Instruction' AND [ExerciseId] IS NULL AND [EvaluatorVersion] IS NULL AND [AnswerJson] IS NULL AND [Feedback] IS NULL AND [Required] = 0 AND [MaxPoints] = 0) OR "
                        + "([Type] = 'Exercise' AND [ExerciseId] IS NOT NULL AND [EvaluatorVersion] IS NOT NULL AND [AnswerJson] IS NOT NULL AND [MaxPoints] BETWEEN 1 AND 100)"
                );
                t.HasCheckConstraint(
                    "CK_SessionActivities_Acknowledgment",
                    "([RequiresAcknowledgment] = 0 OR [Type] = 'Instruction') AND "
                        + "(([AcknowledgedAt] IS NULL AND [AcknowledgmentKey] IS NULL AND [AcknowledgmentExpectedRevision] IS NULL) OR "
                        + "([RequiresAcknowledgment] = 1 AND [AcknowledgedAt] IS NOT NULL AND [AcknowledgmentKey] IS NOT NULL AND [AcknowledgmentExpectedRevision] IS NOT NULL))"
                );
            });
            b.HasKey(a => new { a.SessionId, a.BlockId });
            b.HasIndex(a => new { a.SessionId, a.Position }).IsUnique();
            b.HasIndex(a => new { a.SessionId, a.ExerciseId })
                .IsUnique()
                .HasFilter("[ExerciseId] IS NOT NULL");
            b.Property(a => a.Type).HasConversion<string>().HasMaxLength(32);
            b.Property(a => a.Payload).IsRequired();
            b.Property(a => a.SchemaVersion).IsRequired().HasMaxLength(32);
            b.Property(a => a.EvaluatorVersion).HasMaxLength(32);
            b.Property(a => a.Feedback).HasMaxLength(2000);
            b.Property(a => a.Hint).HasMaxLength(2000);
            b.Property(a => a.AcknowledgmentKey)
                .HasMaxLength(64)
                .UseCollation("Latin1_General_100_BIN2");
            b.HasIndex(a => new { a.SessionId, a.AcknowledgmentKey })
                .IsUnique()
                .HasFilter("[AcknowledgmentKey] IS NOT NULL")
                .HasDatabaseName("UX_SessionActivities_AcknowledgmentKey");
        });

        builder.Entity<SessionAssistance>(b =>
        {
            b.ToTable("SessionAssistance", "learning", t =>
                t.HasCheckConstraint(
                    "CK_SessionAssistance_Kind",
                    "[Kind] IN ('Hint', 'Reveal')"
                )
            );
            b.HasKey(a => new
            {
                a.SessionId,
                a.ExerciseId,
                a.Kind,
            });
            b.Property(a => a.Kind).HasConversion<string>().HasMaxLength(16);
            b.Property(a => a.RequestKey)
                .HasMaxLength(64)
                .IsRequired()
                .UseCollation("Latin1_General_100_BIN2");
            b.HasIndex(a => new { a.SessionId, a.RequestKey })
                .IsUnique()
                .HasDatabaseName("UX_SessionAssistance_RequestKey");
            b.HasOne<SessionActivity>()
                .WithMany()
                .HasForeignKey(a => new { a.SessionId, a.BlockId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SessionCompletion>(b =>
        {
            b.ToTable("SessionCompletions", "learning", t =>
                t.HasCheckConstraint(
                    "CK_SessionCompletions_Score",
                    "[EarnedPoints] BETWEEN 0 AND [MaxPoints] AND "
                        + "(([MaxPoints] = 0 AND [ScorePercent] IS NULL AND [Passed] IS NULL) OR "
                        + "([MaxPoints] > 0 AND [ScorePercent] IS NOT NULL AND [ScorePercent] BETWEEN 0 AND 100))"
                )
            );
            b.HasKey(c => c.SessionId);
            b.Property(c => c.SessionId).ValueGeneratedNever();
            b.Property(c => c.RequestKey).HasMaxLength(64).IsRequired();
            b.Property(c => c.EarnedPoints).HasPrecision(18, 0);
            b.Property(c => c.MaxPoints).HasPrecision(18, 0);
            b.Property(c => c.ScorePercent).HasPrecision(9, 6);
        });
    }

    internal static void ConfigureSessionSubmissions(this ModelBuilder builder)
    {
        builder.Entity<AnswerSubmission>(b =>
        {
            b.ToTable("AnswerSubmissions", "learning", t =>
            {
                t.HasCheckConstraint(
                    "CK_AnswerSubmissions_Attempt",
                    "[AttemptNumber] >= 1"
                );
                t.HasCheckConstraint(
                    "CK_AnswerSubmissions_Points",
                    "[MaxPoints] BETWEEN 1 AND 100 AND "
                        + "(([IsCorrect] = 1 AND [Revealed] = 0 AND [EarnedPoints] = [MaxPoints]) OR "
                        + "(([IsCorrect] = 0 OR [Revealed] = 1) AND [EarnedPoints] = 0) OR "
                        + "([EvaluatorVersion] = 'quiz/1' AND [IsCorrect] = 0 AND [Revealed] = 0 AND [EarnedPoints] > 0 AND [EarnedPoints] < [MaxPoints]))"
                );
            });
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedNever();
            b.Property(a => a.RequestKey)
                .HasMaxLength(64)
                .IsRequired()
                .UseCollation("Latin1_General_100_BIN2");
            b.Property(a => a.PayloadHash).HasMaxLength(64).IsRequired();
            b.Property(a => a.EvaluatorVersion).HasMaxLength(32).IsRequired();
            b.Property(a => a.ResponseJson).IsRequired();
            b.Property(a => a.Feedback).HasMaxLength(2000);
            b.HasOne<SessionActivity>()
                .WithMany()
                .HasForeignKey(a => new { a.SessionId, a.BlockId })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(a => new { a.SessionId, a.RequestKey })
                .IsUnique()
                .HasDatabaseName("UX_AnswerSubmissions_Session_Key");
            b.HasIndex(a => new
                {
                    a.SessionId,
                    a.ExerciseId,
                    a.AttemptNumber,
                })
                .IsUnique()
                .HasDatabaseName(
                    "UX_AnswerSubmissions_Session_Exercise_Attempt"
                );
        });

        builder.Entity<SessionStartRequest>(b =>
        {
            b.ToTable("SessionStartRequests", "learning");
            b.HasKey(r => r.Id);
            b.Property(r => r.Id).ValueGeneratedNever();
            b.Property(r => r.RequestKey).IsRequired().HasMaxLength(64);
            b.Property(r => r.PayloadHash).IsRequired().HasMaxLength(64);
            b.HasOne<Enrollment>()
                .WithMany()
                .HasForeignKey(r => r.EnrollmentId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Session>()
                .WithMany()
                .HasForeignKey(r => r.SessionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(r => new { r.EnrollmentId, r.RequestKey }).IsUnique();
        });
    }
}
