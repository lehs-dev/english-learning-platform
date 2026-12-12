using EStudy.Domain.Content;
using EStudy.Domain.Curricula;
using EStudy.Infrastructure.Retention;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class CurriculumMapping
{
    public static void ConfigureCurriculum(this ModelBuilder builder)
    {
        builder.Entity<CurriculumVersion>(b =>
        {
            b.ToTable("CurriculumVersions", "learning", constraints =>
                constraints.HasCheckConstraint(
                    "CK_CurriculumVersions_Number",
                    "[Number] > 0"
                )
            );
            b.HasKey(version => version.Id);
            b.Property(version => version.Id).ValueGeneratedNever();
            b.Property(version => version.Title).HasMaxLength(160);
            b.Property(version => version.Level)
                .HasConversion<string>()
                .HasMaxLength(2);
            b.HasIndex(version => new { version.PathId, version.Number })
                .IsUnique();
            b.HasMany(version => version.Chapters)
                .WithOne()
                .HasForeignKey(chapter => chapter.CurriculumVersionId)
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(version => version.Chapters)
                .HasField("_chapters")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<CurriculumChapter>(b =>
        {
            b.ToTable("CurriculumChapters", "learning", constraints =>
                constraints.HasCheckConstraint(
                    "CK_CurriculumChapters_Position",
                    "[Position] > 0"
                )
            );
            b.HasKey(chapter => chapter.Id);
            b.Property(chapter => chapter.Id).ValueGeneratedNever();
            b.Property(chapter => chapter.Title).HasMaxLength(160);
            b.HasIndex(chapter => new
                {
                    chapter.CurriculumVersionId,
                    chapter.LogicalId,
                })
                .IsUnique();
            b.HasIndex(chapter => new
                {
                    chapter.CurriculumVersionId,
                    chapter.Position,
                })
                .IsUnique();
            b.HasMany(chapter => chapter.Items)
                .WithOne()
                .HasForeignKey(item => new
                {
                    item.CurriculumVersionId,
                    item.ChapterId,
                })
                .HasPrincipalKey(chapter => new
                {
                    chapter.CurriculumVersionId,
                    chapter.Id,
                })
                .OnDelete(DeleteBehavior.Cascade);
            b.Navigation(chapter => chapter.Items)
                .HasField("_items")
                .UsePropertyAccessMode(PropertyAccessMode.Field);
        });
        builder.Entity<CurriculumItem>(b =>
        {
            b.ToTable("CurriculumItems", "learning", constraints =>
            {
                constraints.HasCheckConstraint(
                    "CK_CurriculumItems_Position",
                    "[Position] > 0"
                );
                constraints.HasCheckConstraint(
                    "CK_CurriculumItems_Resource",
                    """
                    ([Kind] IN ('SentenceLesson', 'GrammarLesson') AND [CourseVersionId] IS NOT NULL AND [LessonId] IS NOT NULL
                     AND [VocabularyCollectionId] IS NULL AND [VocabularyGroupId] IS NULL)
                    OR ([Kind] = 'VocabularyGroup' AND [CourseVersionId] IS NULL AND [LessonId] IS NULL
                     AND [VocabularyCollectionId] IS NOT NULL AND [VocabularyGroupId] IS NOT NULL)
                    """
                );
            });
            b.HasKey(item => item.Id);
            b.Property(item => item.Id).ValueGeneratedNever();
            b.Property(item => item.Kind)
                .HasConversion<string>()
                .HasMaxLength(32);
            b.Ignore(item => item.Resource);
            b.HasIndex(item => new { item.CurriculumVersionId, item.LogicalId })
                .IsUnique();
            b.HasIndex(item => new { item.ChapterId, item.Position })
                .IsUnique();
            b.HasOne<Lesson>()
                .WithMany()
                .HasForeignKey(item => new
                {
                    item.CourseVersionId,
                    item.LessonId,
                })
                .HasPrincipalKey("CourseVersionId", nameof(Lesson.Id))
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<VocabularyGroupRow>()
                .WithMany()
                .HasForeignKey(item => new
                {
                    item.VocabularyCollectionId,
                    item.VocabularyGroupId,
                })
                .HasPrincipalKey(group => new { group.CollectionId, group.Id })
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<LearnerPathSelection>(b =>
        {
            b.ToTable("LearnerPathSelections", "learning", constraints =>
                constraints.HasCheckConstraint(
                    "CK_LearnerPathSelections_Time",
                    "[EndedAt] IS NULL OR [EndedAt] >= [SelectedAt]"
                )
            );
            b.HasKey(selection => selection.Id);
            b.Property(selection => selection.Id).ValueGeneratedNever();
            b.HasOne<CurriculumVersion>()
                .WithMany()
                .HasForeignKey(selection => selection.CurriculumVersionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(selection => selection.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(selection => selection.LearnerId)
                .IsUnique()
                .HasFilter("[EndedAt] IS NULL");
            b.HasIndex(selection => new
            {
                selection.LearnerId,
                selection.SelectedAt,
                selection.Id,
            });
        });
    }
}
