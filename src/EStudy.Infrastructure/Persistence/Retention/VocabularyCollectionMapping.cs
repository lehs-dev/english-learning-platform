using EStudy.Domain.Content;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class VocabularyCollectionMapping
{
    public static void ConfigureVocabularyCollections(this ModelBuilder builder)
    {
        builder.Entity<VocabularyCollectionRow>(b =>
        {
            b.ToTable("VocabularyCollections", "retention");
            b.HasKey(collection => collection.Id);
            b.Property(collection => collection.Id).ValueGeneratedNever();
            b.Property(collection => collection.Slug)
                .HasMaxLength(80)
                .UseCollation("Latin1_General_100_BIN2");
            b.Property(collection => collection.Title).HasMaxLength(160);
            b.HasIndex(collection => collection.Slug).IsUnique();
        });
        builder.Entity<VocabularyGroupRow>(b =>
        {
            b.ToTable("VocabularyGroups", "retention", constraints =>
            {
                constraints.HasCheckConstraint(
                    "CK_VocabularyGroups_Position",
                    "[Position] >= 1"
                );
                constraints.HasCheckConstraint(
                    "CK_VocabularyGroups_Level",
                    "[Level] IN ('A1', 'A2', 'B1', 'B2', 'C1', 'C2')"
                );
            });
            b.HasKey(group => group.Id);
            b.Property(group => group.Id).ValueGeneratedNever();
            b.Property(group => group.Title).HasMaxLength(160);
            b.Property(group => group.Level)
                .HasConversion<string>()
                .HasMaxLength(2);
            b.HasOne<VocabularyCollectionRow>()
                .WithMany()
                .HasForeignKey(group => group.CollectionId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Topic>()
                .WithMany()
                .HasForeignKey(group => group.TopicId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(group => new { group.CollectionId, group.Position })
                .IsUnique();
        });
        builder.Entity<VocabularyGroupEntryRow>(b =>
        {
            b.ToTable("VocabularyGroupEntries", "retention", constraints =>
                constraints.HasCheckConstraint(
                    "CK_VocabularyGroupEntries_Position",
                    "[Position] >= 1"
                )
            );
            b.HasKey(membership => new
            {
                membership.GroupId,
                membership.EntryId,
            });
            b.HasOne<VocabularyGroupRow>()
                .WithMany()
                .HasForeignKey(membership => membership.GroupId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<VocabularyEntry>()
                .WithMany()
                .HasForeignKey(membership => membership.EntryId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(membership => new
                {
                    membership.GroupId,
                    membership.Position,
                })
                .IsUnique();
        });
    }
}
