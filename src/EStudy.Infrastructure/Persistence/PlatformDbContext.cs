using EStudy.Infrastructure.Persistence.Platform;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace EStudy.Infrastructure.Persistence;

// The SQL baseline owns cross-aggregate FKs, filtered indexes, triggers and views.
// Keep nullable composite references (lesson/class, lesson/section) out of EF keys.
public sealed class PlatformDbContext(
    DbContextOptions<PlatformDbContext> options,
    PlatformModel? schema = null
) : IdentityDbContext<IdentityUser<Guid>, IdentityRole<Guid>, Guid>(options)
{
    internal bool WithLearningSetup => schema?.WithLearningSetup ?? false;

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.HasDefaultSchema("dbo");
        model
            .Entity<IdentityUser<Guid>>()
            .HasIndex(u => u.NormalizedEmail)
            .IsUnique();
        model.Entity<IdentityRole<Guid>>(b =>
        {
            b.ToTable("AspNetRoles", t => t.UseSqlOutputClause(false));
            b.Property(r => r.Name).IsRequired();
            b.Property(r => r.NormalizedName).IsRequired();
        });
        model.Entity<IdentityUserRole<Guid>>(b =>
        {
            b.ToTable("AspNetUserRoles", t => t.UseSqlOutputClause(false));
            b.HasIndex(r => r.UserId).IsUnique();
        });
        model.Entity<IdentityUserToken<Guid>>(b =>
        {
            b.Property(t => t.Name).HasMaxLength(128);
            b.Property(t => t.LoginProvider).HasMaxLength(128);
        });
        model.Entity<IdentityUserLogin<Guid>>(b =>
        {
            b.Property(t => t.LoginProvider).HasMaxLength(128);
            b.Property(t => t.ProviderKey).HasMaxLength(128);
        });
        ProfilesMapping.Configure(model, WithLearningSetup);
        ClassroomMapping.Configure(model);
        CatalogMapping.Configure(model);
        AttemptsMapping.Configure(model);
        PlanningMapping.Configure(model);
        LexiconMapping.Configure(model);
        CardsMapping.Configure(model);
        SocialMapping.Configure(model);

        // SQL datetime2 contains UTC but SqlClient materializes Unspecified.
        var utc = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        );
        foreach (
            var property in model
                .Model.GetEntityTypes()
                .SelectMany(t => t.GetProperties())
        )
            if (
                property.ClrType == typeof(DateTime)
                || property.ClrType == typeof(DateTime?)
            )
                property.SetValueConverter(utc);
    }
}
