using EStudy.Domain.Identity.Profiles;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class ProfilesMapping
{
    public static void Configure(ModelBuilder model, bool withLearningSetup)
    {
        model.Entity<AccountProfile>(b =>
        {
            b.ToTable("Profiles", "app", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.AccountKind)
                .HasColumnType("varchar(12)")
                .UseCollation("Latin1_General_100_BIN2");
            b.Property(x => x.Handle).HasColumnType("nvarchar(40)");
            b.Property(x => x.PublicCode).HasColumnType("varchar(32)");
            b.HasIndex(x => x.Handle).IsUnique();
            b.HasIndex(x => x.PublicCode).IsUnique();
            b.Property(x => x.DisplayName).HasColumnType("nvarchar(100)");
            b.Property(x => x.AvatarUrl).HasColumnType("nvarchar(600)");
            b.Property(x => x.State).HasColumnType("varchar(12)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<LearnerProfile>(b =>
        {
            b.ToTable("Learners", "app", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.CurrentLevel).IsRequired(!withLearningSetup);
            b.Property(x => x.TargetLevel).IsRequired(!withLearningSetup);
            b.Property(x => x.Goal).HasColumnType("nvarchar(240)");
            b.Property(x => x.Accent).HasColumnType("varchar(2)");
            b.Property(x => x.TimeZoneId).HasColumnType("nvarchar(80)");
            b.Property(x => x.OnboardedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<TeacherProfile>(b =>
        {
            b.ToTable("Teachers", "app", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.Education).HasColumnType("nvarchar(320)");
            b.Property(x => x.Bio).HasColumnType("nvarchar(2000)");
            b.Property(x => x.State).HasColumnType("varchar(12)");
            b.Property(x => x.DecidedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Reason).HasColumnType("nvarchar(600)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<AuditEvent>(b =>
        {
            b.ToTable("AuditEvents", "app", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.ActionCode).HasColumnType("varchar(64)");
            b.Property(x => x.TargetType).HasColumnType("varchar(48)");
            b.Property(x => x.TargetKey).HasColumnType("nvarchar(128)");
            b.Property(x => x.OldState).HasColumnType("nvarchar(80)");
            b.Property(x => x.NewState).HasColumnType("nvarchar(80)");
            b.Property(x => x.Reason).HasColumnType("nvarchar(600)");
            b.Property(x => x.OccurredAt).HasColumnType("datetime2(3)");
        });
    }
}
