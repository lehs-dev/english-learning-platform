using EStudy.Domain.Social;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class SocialMapping
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<Friendship>(b =>
        {
            b.ToTable("Friendships", "social", t =>
                t.UseSqlOutputClause(false)
            );
            b.HasKey(x => new { x.LowId, x.HighId });
            b.Property(x => x.State).HasColumnType("varchar(10)");
            b.Property(x => x.RequestedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.ChangedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<DirectMessage>(b =>
        {
            b.ToTable("Messages", "social", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Body).HasColumnType("nvarchar(3000)");
            b.Property(x => x.SentAt).HasColumnType("datetime2(3)");
            b.Property(x => x.ReadAt).HasColumnType("datetime2(3)");
        });
    }
}
