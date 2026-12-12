using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class LeaderboardModerationMapping
{
    internal static void ConfigureLeaderboardModeration(
        this ModelBuilder builder
    )
    {
        builder.Entity<LeaderboardModerationEvent>(b =>
        {
            b.ToTable("LeaderboardModerationEvents", "engagement", t =>
            {
                t.HasCheckConstraint(
                    "CK_LeaderboardModeration_Reason",
                    "LEN(LTRIM(RTRIM([Reason]))) BETWEEN 1 AND 1000"
                );
                t.HasCheckConstraint(
                    "CK_LeaderboardModeration_Utc",
                    "DATEPART(TZOFFSET,[OccurredAt])=0"
                );
                t.HasCheckConstraint(
                    "CK_LeaderboardModeration_Predecessor",
                    "([PreviousEventId] IS NULL AND [Excluded]=1) OR ([PreviousEventId] IS NOT NULL AND [PreviousEventId]<>[Id])"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.HasAlternateKey(x => new { x.LearnerId, x.Id });
            b.Property(x => x.Reason).HasMaxLength(1000);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.ActorId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<LeaderboardModerationEvent>()
                .WithMany()
                .HasForeignKey(x => new { x.LearnerId, x.PreviousEventId })
                .HasPrincipalKey(x => new { x.LearnerId, x.Id })
                .OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.LearnerId, x.PreviousEventId })
                .IsUnique()
                .HasFilter(null);
            b.HasIndex(x => new { x.ActorId, x.RequestId }).IsUnique();
        });
    }
}
