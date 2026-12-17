using EStudy.Domain.Engagement.Planning;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class PlanningMapping
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<StudyPlan>(b =>
        {
            b.ToTable("Plans", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.State).HasColumnType("varchar(12)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<StudyTask>(b =>
        {
            b.ToTable("Tasks", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.CancelledAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<LearningDay>(b =>
        {
            b.ToTable("StudyDays", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => new { x.LearnerId, x.StudyDate });
            b.Property(x => x.TimeZoneId).HasColumnType("nvarchar(80)");
            b.Property(x => x.StartUtc).HasColumnType("datetime2(3)");
            b.Property(x => x.EndUtc).HasColumnType("datetime2(3)");
            b.Property(x => x.CheckedInAt).HasColumnType("datetime2(3)");
        });
        model.Entity<XpAward>(b =>
        {
            b.ToTable("XpEvents", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Kind).HasColumnType("varchar(10)");
            b.Property(x => x.ModerationReason).HasColumnType("nvarchar(1000)");
            b.Property(x => x.AwardedAt).HasColumnType("datetime2(3)");
        });
        model.Entity<LevelThreshold>(b =>
        {
            b.ToTable("LevelThresholds", "study", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => x.LevelNo);
            b.Property(x => x.LevelNo).ValueGeneratedNever();
            b.Property(x => x.Label).HasColumnType("nvarchar(80)");
        });
    }
}
