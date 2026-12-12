using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class AuditMapping
{
    internal static void ConfigureGovernanceAudit(this ModelBuilder builder)
    {
        builder.Entity<GovernanceAuditLog>(b =>
        {
            b.ToTable("AuditLogs", "governance", t =>
                t.HasCheckConstraint(
                    "CK_AuditLogs_SafeDetails",
                    "[SafeDetails] IS NULL OR ISJSON([SafeDetails]) = 1"
                )
            );
            b.HasKey(a => a.Id);
            b.Property(a => a.Id).ValueGeneratedNever();
            b.Property(a => a.Action).HasMaxLength(64);
            b.Property(a => a.TargetType).HasMaxLength(64);
            b.Property(a => a.Outcome).HasMaxLength(64);
            b.Property(a => a.CorrelationId).HasMaxLength(64);
            b.Property(a => a.SafeDetails).HasMaxLength(2000);
            b.HasIndex(a => new { a.OccurredAt, a.Id });
            b.HasIndex(a => new
            {
                a.TargetType,
                a.TargetId,
                a.OccurredAt,
            });
            b.HasIndex(a => new { a.ActorId, a.OccurredAt });
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(a => a.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
