using EStudy.Domain.Retention.Lexicon;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence.Platform;

internal static class LexiconMapping
{
    public static void Configure(ModelBuilder model)
    {
        model.Entity<DictionaryEntry>(b =>
        {
            b.ToTable("Entries", "lex", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Headword).HasColumnType("nvarchar(140)");
            b.Property(x => x.PartOfSpeech).HasColumnType("varchar(24)");
            b.Property(x => x.FamilyKey).HasColumnType("nvarchar(140)");
            b.Property(x => x.IpaUk).HasColumnType("nvarchar(180)");
            b.Property(x => x.IpaUs).HasColumnType("nvarchar(180)");
            b.Property(x => x.PastSimple).HasColumnType("nvarchar(140)");
            b.Property(x => x.PastParticiple).HasColumnType("nvarchar(140)");
            b.Property(x => x.SourceNote).HasColumnType("nvarchar(400)");
            b.Property(x => x.State).HasColumnType("varchar(10)");
            b.Property(x => x.Stamp).IsRowVersion();
        });
        model.Entity<WordSense>(b =>
        {
            b.ToTable("Senses", "lex", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.MeaningVi).HasColumnType("nvarchar(350)");
            b.Property(x => x.ExplanationVi).HasColumnType("nvarchar(2000)");
            b.Property(x => x.DefinitionEn).HasColumnType("nvarchar(1200)");
        });
        model.Entity<WordUsage>(b =>
        {
            b.ToTable("Usages", "lex", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Kind).HasColumnType("varchar(16)");
            b.Property(x => x.TextEn).HasColumnType("nvarchar(900)");
            b.Property(x => x.TextVi).HasColumnType("nvarchar(900)");
        });
        model.Entity<Affix>(b =>
        {
            b.ToTable("Affixes", "lex", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Kind).HasColumnType("varchar(8)");
            b.Property(x => x.Form).HasColumnType("nvarchar(40)");
            b.Property(x => x.MeaningVi).HasColumnType("nvarchar(400)");
        });
        model.Entity<EntryAffix>(b =>
        {
            b.ToTable("EntryAffixes", "lex", t => t.UseSqlOutputClause(false));
            b.HasKey(x => new { x.EntryId, x.SortNo });
        });
        model.Entity<SpeechSound>(b =>
        {
            b.ToTable("Sounds", "lex", t => t.UseSqlOutputClause(false));
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityColumn();
            b.Property(x => x.Accent).HasColumnType("varchar(2)");
            b.Property(x => x.Symbol).HasColumnType("nvarchar(40)");
            b.Property(x => x.Category).HasColumnType("nvarchar(80)");
            b.Property(x => x.GuideVi).HasColumnType("nvarchar(1800)");
        });
    }
}
