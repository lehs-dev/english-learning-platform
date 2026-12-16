using EStudy.Domain.Content;
using EStudy.Domain.Learning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class TeacherAssignmentMapping
{
    internal static void ConfigureTeacherAssignments(this ModelBuilder model)
    {
        model
            .Entity<LearningRelationship>()
            .HasAlternateKey(r => new
            {
                r.Id,
                r.EnrollmentId,
                r.CourseVersionId,
            });
        model.Entity<TeacherAssignment>(b =>
        {
            b.ToTable("TeacherAssignments", "learning", t =>
            {
                t.HasCheckConstraint(
                    "CK_TeacherAssignments_Instruction",
                    "LEN([Instructions]) BETWEEN 1 AND 2000"
                );
                t.HasCheckConstraint(
                    "CK_TeacherAssignments_Cancel",
                    "([CancelledAt] IS NULL AND [CancelReason] IS NULL) OR ([CancelledAt] IS NOT NULL AND [CancelledAt]>=[AssignedAt])"
                );
                t.HasCheckConstraint(
                    "CK_TeacherAssignments_Feedback",
                    "([Feedback] IS NULL AND [FeedbackAt] IS NULL) OR ([Feedback] IS NOT NULL AND LEN([Feedback]) BETWEEN 1 AND 1000 AND [FeedbackAt] IS NOT NULL AND [FeedbackAt]>=[AssignedAt] AND [CancelledAt] IS NULL)"
                );
                t.HasCheckConstraint(
                    "CK_TeacherAssignments_Previous",
                    "[PreviousAssignmentId] IS NULL OR [PreviousAssignmentId]<>[Id]"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.Property(x => x.Instructions).IsRequired().HasMaxLength(2000);
            b.Property(x => x.CancelReason).HasMaxLength(500);
            b.Property(x => x.Feedback).HasMaxLength(1000);
            b.HasAlternateKey(x => new
            {
                x.Id,
                x.RelationshipId,
                x.LessonId,
            });
            b.HasIndex(x => new { x.RelationshipId, x.LessonId })
                .IsUnique()
                .HasFilter("[PreviousAssignmentId] IS NULL");
            b.HasIndex(x => x.PreviousAssignmentId)
                .IsUnique()
                .HasFilter("[PreviousAssignmentId] IS NOT NULL");
            b.HasIndex(x => new
            {
                x.RelationshipId,
                x.AssignedAt,
                x.Id,
            });
            b.HasIndex(x => new
            {
                x.EnrollmentId,
                x.DueAt,
                x.Id,
            });
            b.HasOne<LearningRelationship>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.RelationshipId,
                    x.EnrollmentId,
                    x.CourseVersionId,
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.EnrollmentId,
                    x.CourseVersionId,
                })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Lesson>()
                .WithMany()
                .HasForeignKey(x => new { x.CourseVersionId, x.LessonId })
                .HasPrincipalKey("CourseVersionId", nameof(Lesson.Id))
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<TeacherAssignment>()
                .WithMany()
                .HasForeignKey(x => new
                {
                    x.PreviousAssignmentId,
                    x.RelationshipId,
                    x.LessonId,
                })
                .HasPrincipalKey(x => new
                {
                    x.Id,
                    x.RelationshipId,
                    x.LessonId,
                })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
