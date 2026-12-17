using EStudy.Domain.Learning.Attempts;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class AttemptsMapping
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<LearningAttempt>(b =>
        {
            b.ToTable("Attempts", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.StudyTaskId).HasColumnType("bigint");
            b.Property(x => x.Module).HasColumnType("varchar(12)");
            b.Property(x => x.Mode).HasColumnType("varchar(16)");
            b.Property(x => x.Intent).HasColumnType("varchar(10)");
            b.Property(x => x.EndReason).HasColumnType("nvarchar(160)");
            b.Property(x => x.State).HasColumnType("varchar(12)");
            b.Property(x => x.StartedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.UpdatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.EndedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.ScorePct).HasColumnType("decimal(9,6)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<BlockResult>(b =>
        {
            b.ToTable("BlockResults", "study", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => new { x.AttemptId, x.BlockId });
            b.Property(x => x.AnswerText).HasColumnType("nvarchar(max)");
            b.Property(x => x.DraftText).HasColumnType("nvarchar(max)");
            b.Property(x => x.DoneAt).HasColumnType("datetime2(3)");
            b.Property(x => x.UpdatedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<AttemptAction>(b =>
        {
            b.ToTable("AttemptActions", "study", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.RequestKey)
                .HasColumnType("nvarchar(128)")
                .UseCollation("Latin1_General_100_BIN2");
            b.Property(x => x.PayloadHash).HasColumnType("binary(32)");
            b.Property(x => x.Kind).HasColumnType("varchar(16)");
            b.Property(x => x.AnswerJson).HasColumnType("nvarchar(max)");
            b.Property(x => x.ResponseJson).HasColumnType("nvarchar(max)");
            b.Property(x => x.OccurredAt).HasColumnType("datetime2(3)");
        });
    }
}
