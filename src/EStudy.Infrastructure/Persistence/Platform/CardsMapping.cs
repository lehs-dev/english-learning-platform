using EStudy.Domain.Retention.Cards;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class CardsMapping
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<Deck>(b =>
        {
            b.ToTable("Decks", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Title).HasColumnType("nvarchar(120)");
            b.Property(x => x.CreatedAt).HasColumnType("datetime2(3)");
        });
        model.Entity<ReviewCard>(b =>
        {
            b.ToTable("Cards", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.CustomEn).HasColumnType("nvarchar(140)");
            b.Property(x => x.CustomVi).HasColumnType("nvarchar(350)");
            b.Property(x => x.DueAt).HasColumnType("datetime2(3)");
            b.Property(x => x.LastReviewedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.AddedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<DeckCard>(b =>
        {
            b.ToTable("DeckCards", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => new { x.DeckId, x.CardId });
            b.Property(x => x.AddedAt).HasColumnType("datetime2(3)");
        });
        model.Entity<CardReview>(b =>
        {
            b.ToTable("Reviews", "study", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Rating).HasColumnType("varchar(8)");
            b.Property(x => x.ReviewedAt).HasColumnType("datetime2(3)");
            b.Property(x => x.OldDueAt).HasColumnType("datetime2(3)");
            b.Property(x => x.NextDueAt).HasColumnType("datetime2(3)");
            b.Property(x => x.Algorithm).HasColumnType("varchar(32)");
        });
    }
}
