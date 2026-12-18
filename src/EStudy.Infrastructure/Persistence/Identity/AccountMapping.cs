using EStudy.Domain.Learning;
using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class AccountMapping
{
    internal static void ConfigureAccounts(this ModelBuilder builder)
    {
        builder
            .Entity<IdentityUser<Guid>>()
            .HasIndex(user => user.NormalizedEmail)
            .IsUnique()
            .HasFilter("[NormalizedEmail] IS NOT NULL");

        builder.Entity<LearningProfile>(b =>
        {
            b.ToTable("LearningProfiles", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_LearningProfiles_Level",
                    "[Level] IN ('A1','A2','B1','B2','C1','C2')"
                );
                t.HasCheckConstraint(
                    "CK_LearningProfiles_Minutes",
                    "[DailyMinutes] BETWEEN 5 AND 180"
                );
                t.HasCheckConstraint(
                    "CK_LearningProfiles_Accent",
                    "[Accent] IS NULL OR [Accent] IN ('US','UK')"
                );
                t.HasCheckConstraint(
                    "CK_LearningProfiles_DisplayMode",
                    "[LeaderboardDisplayMode] IN ('ShowName','Anonymous')"
                );
            });
            b.HasKey(p => p.UserId);
            b.Property(p => p.UserId).ValueGeneratedNever();
            b.Property(p => p.Level).HasConversion<string>().HasMaxLength(8);
            b.Property(p => p.Goal).HasMaxLength(500).IsRequired();
            b.Property(p => p.Accent).HasMaxLength(32);
            b.Property(p => p.TimeZoneId).HasMaxLength(128).IsRequired();
            b.Property(p => p.LeaderboardDisplayMode)
                .HasMaxLength(16)
                .IsRequired();
            b.Property(p => p.LeaderboardDisplayName).HasMaxLength(40);
            b.Property(p => p.Rev).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>()
                .WithOne()
                .HasForeignKey<LearningProfile>(p => p.UserId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        builder.Entity<AccountState>(b =>
        {
            b.ToTable("AccountStates", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_AccountStates_Kind",
                    "[AccountKind] IN ('Learner','Teacher','Admin')"
                );
                t.HasCheckConstraint(
                    "CK_AccountStates_Activation",
                    "([ActivationState] = 'Active' AND [ActivatedAt] IS NOT NULL) OR ([ActivationState] = 'PendingActivation' AND [ActivatedAt] IS NULL)"
                );
                t.HasCheckConstraint(
                    "CK_AccountStates_Suspension",
                    "[IsSuspended] = 0 OR ([SuspendedAt] IS NOT NULL AND [Reason] IS NOT NULL)"
                );
            });
            b.HasKey(s => s.UserId);
            b.Property(s => s.UserId).ValueGeneratedNever();
            b.Property(s => s.AccountKind).HasMaxLength(16).IsRequired();
            b.Property(s => s.ActivationState).HasMaxLength(24).IsRequired();
            b.Property(s => s.DisplayName).HasMaxLength(40);
            b.Property(s => s.Handle).HasMaxLength(40);
            b.Property(s => s.PublicCode).HasMaxLength(32).IsRequired();
            b.HasIndex(s => s.Handle)
                .IsUnique()
                .HasFilter("[Handle] IS NOT NULL");
            b.HasIndex(s => s.PublicCode).IsUnique();
            b.Property(s => s.Reason).HasMaxLength(1000);
            b.Property(s => s.Rev).IsConcurrencyToken();
            b.HasOne<IdentityUser<Guid>>()
                .WithOne()
                .HasForeignKey<AccountState>(s => s.UserId)
                .OnDelete(DeleteBehavior.NoAction);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(s => s.SuspendedBy)
                .OnDelete(DeleteBehavior.NoAction);
        });

        // Use Identity's 128-character key limit to stay within SQL Server's clustered key limit.
        builder.Entity<IdentityUserLogin<Guid>>(b =>
        {
            b.Property(login => login.LoginProvider).HasMaxLength(128);
            b.Property(login => login.ProviderKey).HasMaxLength(128);
        });

        builder.Entity<IdentityUserToken<Guid>>(b =>
        {
            b.Property(token => token.LoginProvider).HasMaxLength(128);
            b.Property(token => token.Name).HasMaxLength(128);
        });
    }
}
