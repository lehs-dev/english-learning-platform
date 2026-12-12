using EStudy.Domain.Content;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class LessonMapping
{
    internal static void ConfigureLessons(this ModelBuilder builder)
    {
        builder.Entity<Section>(b =>
        {
            b.ToTable("Sections", "content", t =>
                t.HasCheckConstraint("CK_Sections_Position", "[Position] >= 1")
            );
            b.HasKey(s => s.Id);
            b.Property(s => s.Id).ValueGeneratedNever();
            b.Property(s => s.Title).HasMaxLength(160).IsRequired();
            b.Property(s => s.Objective).HasMaxLength(1000);
            b.Property(s => s.IsDefault).IsRequired();
            b.HasIndex("CourseVersionId", nameof(Section.Position)).IsUnique();
            b.HasIndex("CourseVersionId", nameof(Section.LogicalId))
                .IsUnique()
                .HasFilter("[LogicalId] IS NOT NULL");
            b.HasMany(s => s.Lessons)
                .WithOne()
                .HasForeignKey(l => l.SectionId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(s => s.Lessons)
                .HasField("_lessons")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<Lesson>(b =>
        {
            b.ToTable("Lessons", "content", t =>
            {
                t.HasCheckConstraint("CK_Lessons_Position", "[Position] >= 1");
                t.HasCheckConstraint(
                    "CK_Lessons_Threshold",
                    "[PassThresholdOverride] BETWEEN 0 AND 100"
                );
            });
            b.Property(l => l.PassThresholdOverride).HasPrecision(9, 6);
            b.HasKey(l => l.Id);
            b.Property(l => l.Id).ValueGeneratedNever();
            b.Property(l => l.Title).HasMaxLength(160).IsRequired();
            b.HasIndex(nameof(Lesson.SectionId), nameof(Lesson.Position))
                .IsUnique();
            b.HasIndex("CourseVersionId", nameof(Lesson.LogicalId))
                .IsUnique()
                .HasFilter("[LogicalId] IS NOT NULL");
            // Alternate key so Sessions can reference the (version, lesson)
            // pair the design pins, not just the lesson id.
            b.HasAlternateKey("CourseVersionId", nameof(Lesson.Id));
            // A lesson is an ordered list of blocks; the legacy single
            // Instruction column was replaced by instruction blocks (UC-20).
            b.HasMany(l => l.Blocks)
                .WithOne()
                .HasForeignKey(x => x.LessonId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(l => l.Blocks)
                .HasField("_blocks")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });

        builder.Entity<ContentBlock>(b =>
        {
            b.ToTable("ContentBlocks", "content", t =>
            {
                t.HasCheckConstraint(
                    "CK_ContentBlocks_Position",
                    "[Position] >= 1"
                );
                t.HasCheckConstraint(
                    "CK_ContentBlocks_Acknowledgment",
                    "[RequiresAcknowledgment] = 0 OR [Type] = 'Instruction'"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Type)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();
            b.Property(x => x.Payload).IsRequired();
            b.Property(x => x.SchemaVersion).HasMaxLength(32).IsRequired();
            b.HasIndex(
                    nameof(ContentBlock.LessonId),
                    nameof(ContentBlock.Position)
                )
                .IsUnique();
            // One exercise per block at most (instruction blocks have none);
            // the Exercise row is the dependent and cascades with its block.
            b.HasOne(x => x.Exercise)
                .WithOne()
                .HasForeignKey<Exercise>(e => e.BlockId)
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(x => x.Exercise);
        });

        builder.Entity<Exercise>(b =>
        {
            b.ToTable("Exercises", "content", t =>
                t.HasCheckConstraint(
                    "CK_Exercises_MaxPoints",
                    "[MaxPoints] BETWEEN 1 AND 100"
                )
            );
            b.HasKey(e => e.Id);
            b.Property(e => e.Id).ValueGeneratedNever();
            b.Property(e => e.EvaluatorVersion).HasMaxLength(32).IsRequired();
            b.Property(e => e.AnswerJson).IsRequired();
            b.Property(e => e.Feedback).HasMaxLength(2000);
            b.Property(e => e.Hint).HasMaxLength(2000);
            b.Property(e => e.Required).IsRequired();
            b.Property(e => e.MaxPoints).IsRequired();
            b.HasIndex(e => e.BlockId).IsUnique();
        });
    }
}
