using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class IdentityGovernanceMapping
{
    internal static void ConfigureIdentityGovernance(this ModelBuilder builder)
    {
        builder.Entity<RoleGovernanceState>(b =>
        {
            b.ToTable("RoleStates", "identity");
            b.HasKey(x => x.RoleId);
            b.Property(x => x.RoleId).ValueGeneratedNever();
            b.HasOne<IdentityRole<Guid>>()
                .WithOne()
                .HasForeignKey<RoleGovernanceState>(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<GovernedRoleGrant>(b =>
        {
            b.ToTable("GovernedRoleGrants", "identity");
            b.HasKey(x => new { x.RoleId, x.PermissionCode });
            b.Property(x => x.PermissionCode)
                .HasMaxLength(64)
                .UseCollation("Latin1_General_100_BIN2");
            b.HasOne<IdentityRole<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.RoleId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.GrantedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AccountGovernanceState>(b =>
        {
            b.ToTable("AccountGovernanceStates", "identity", t =>
                t.HasCheckConstraint(
                    "CK_AccountGovernanceStates_Epoch",
                    "[AuthorizationEpoch] >= 0"
                )
            );
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.AuthorizationEpoch).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>()
                .WithOne()
                .HasForeignKey<AccountGovernanceState>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<AccountSuspensionEvent>(b =>
        {
            b.ToTable("AccountSuspensionEvents", "governance", t =>
                t.HasCheckConstraint(
                    "CK_AccountSuspensionEvents_Reason",
                    "LEN([Reason]) BETWEEN 1 AND 1000"
                )
            );
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Reason).HasMaxLength(1000).IsRequired();
            b.HasIndex(x => new { x.UserId, x.Revision }).IsUnique();
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
