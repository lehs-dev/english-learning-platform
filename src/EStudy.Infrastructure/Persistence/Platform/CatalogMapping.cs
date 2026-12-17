using EStudy.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class CatalogMapping
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<Topic>(b =>
        {
            b.ToTable("Topics", "catalog", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Slug).HasColumnType("varchar(100)");
            b.Property(x => x.Name).HasColumnType("nvarchar(140)");
        });
        model.Entity<Asset>(b =>
        {
            b.ToTable("Assets", "catalog", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Kind).HasColumnType("varchar(12)");
            b.Property(x => x.Location).HasColumnType("nvarchar(1200)");
            b.Property(x => x.SourceName).HasColumnType("nvarchar(240)");
            b.Property(x => x.LicenseNote).HasColumnType("nvarchar(500)");
            b.Property(x => x.State).HasColumnType("varchar(12)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
        });
        model.Entity<Lesson>(b =>
        {
            b.ToTable("Lessons", "catalog", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Module).HasColumnType("varchar(12)");
            b.Property(x => x.Visibility).HasColumnType("varchar(10)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<LessonVersion>(b =>
        {
            b.ToTable("LessonVersions", "catalog", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Title).HasColumnType("nvarchar(240)");
            b.Property(x => x.CompletionRule).HasColumnType("varchar(18)");
            b.Property(x => x.State).HasColumnType("varchar(10)");
            b.Property(x => x.SourceName).HasColumnType("nvarchar(180)");
            b.Property(x => x.SourceUrl).HasColumnType("nvarchar(900)");
            b.Property(x => x.SourcePublishedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.PublishedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<VersionTopic>(b =>
        {
            b.ToTable("VersionTopics", "catalog", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => new { x.VersionId, x.TopicId });
        });
        model.Entity<LessonBlock>(b =>
        {
            b.ToTable("Blocks", "catalog", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Kind).HasColumnType("varchar(12)");
            b.Property(x => x.TextEn).HasColumnType("nvarchar(max)");
            b.Property(x => x.TextVi).HasColumnType("nvarchar(max)");
            b.Property(x => x.Unit).HasColumnType("varchar(10)");
            b.Property(x => x.Hint).HasColumnType("nvarchar(800)");
            b.Property(x => x.Explanation).HasColumnType("nvarchar(1500)");
            b.Property(x => x.AcceptedJson).HasColumnType("nvarchar(max)");
        });
        model.Entity<Choice>(b =>
        {
            b.ToTable("Choices", "catalog", t => t.UseSqlOutputClause(false));
            b.HasKey(x => new { x.BlockId, x.ChoiceNo });
            b.Property(x => x.Label).HasColumnType("nvarchar(1200)");
        });
        model.Entity<LearningPathVersion>(b =>
        {
            b.ToTable("Paths", "catalog", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Code).HasColumnType("varchar(60)");
            b.Property(x => x.Title).HasColumnType("nvarchar(200)");
            b.Property(x => x.Kind).HasColumnType("varchar(16)");
            b.Property(x => x.Accent).HasColumnType("varchar(2)");
            b.Property(x => x.State).HasColumnType("varchar(12)");
            b.Property(x => x.PublishedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<PathGroup>(b =>
        {
            b.ToTable("PathGroups", "catalog", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Title).HasColumnType("nvarchar(180)");
            b.Property(x => x.Skill).HasColumnType("varchar(16)");
        });
        model.Entity<PathItem>(b =>
        {
            b.ToTable("PathItems", "catalog", t => t.UseSqlOutputClause(false));
            b.HasKey(x => new { x.GroupId, x.LessonId });
            b.Property(x => x.Module).HasColumnType("varchar(12)");
        });
    }
}
