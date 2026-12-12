using EStudy.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class AdminMfaMapping
{
    internal static void ConfigureAdminMfa(this ModelBuilder model)
    {
        model.Entity<AdminMfaFactor>(b =>
        {
            b.ToTable("AdminMfaFactors", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_AdminMfaFactors_RecoveryHashes",
                    "ISJSON([RecoveryHashes]) = 1"
                );
                t.HasCheckConstraint(
                    "CK_AdminMfaFactors_Step",
                    "[LastAcceptedStep] >= 0"
                );
            });
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.ProtectedSecret).HasMaxLength(1024);
            b.Property(x => x.RecoveryHashes).HasMaxLength(1000);
            b.HasOne<IdentityUser<Guid>>()
                .WithOne()
                .HasForeignKey<AdminMfaFactor>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AdminMfaSession>(b =>
        {
            b.ToTable("AdminMfaSessions", "identity", t =>
            {
                t.HasCheckConstraint(
                    "CK_AdminMfaSessions_Epoch",
                    "[AuthorizationEpoch] >= 0"
                );
                t.HasCheckConstraint(
                    "CK_AdminMfaSessions_Proof",
                    "([ProofIssuedAt] IS NULL AND [ProofExpiresAt] IS NULL AND [StepUpAt] IS NULL) OR ([ProofIssuedAt] IS NOT NULL AND [ProofExpiresAt] IS NOT NULL AND [StepUpAt] IS NOT NULL AND [ProofExpiresAt] > [ProofIssuedAt] AND [ProofExpiresAt] <= DATEADD(hour,8,[ProofIssuedAt]) AND [StepUpAt] >= [ProofIssuedAt] AND [StepUpAt] < [ProofExpiresAt])"
                );
                t.HasCheckConstraint(
                    "CK_AdminMfaSessions_Challenge",
                    "([ChallengeId] IS NULL AND [ChallengeKind] IS NULL AND [ChallengeExpiresAt] IS NULL AND [PasswordVerifiedAt] IS NULL AND [PendingProtectedSecret] IS NULL) OR ([ChallengeId] IS NOT NULL AND [ChallengeExpiresAt] IS NOT NULL AND [ChallengeKind] IS NOT NULL AND (([ChallengeKind] = 'Verify' AND [PasswordVerifiedAt] IS NULL AND [PendingProtectedSecret] IS NULL) OR ([ChallengeKind] IN ('Enroll','Rotate') AND [PasswordVerifiedAt] IS NOT NULL AND [PendingProtectedSecret] IS NOT NULL)))"
                );
                t.HasCheckConstraint(
                    "CK_AdminMfaSessions_Revoked",
                    "[RevokedAt] IS NULL OR ([ChallengeId] IS NULL AND [ProofIssuedAt] IS NULL)"
                );
            });
            b.HasKey(x => x.SessionId);
            b.Property(x => x.SessionId).ValueGeneratedNever();
            b.Property(x => x.SecurityStamp).HasMaxLength(256);
            b.Property(x => x.ChallengeKind).HasMaxLength(16);
            b.Property(x => x.PendingProtectedSecret).HasMaxLength(1024);
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => x.ChallengeId)
                .IsUnique()
                .HasFilter("[ChallengeId] IS NOT NULL");
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<AdminMfaThrottle>(b =>
        {
            b.ToTable("AdminMfaThrottles", "identity", t =>
                t.HasCheckConstraint(
                    "CK_AdminMfaThrottles_Json",
                    "ISJSON([Failures]) = 1"
                )
            );
            b.HasKey(x => x.UserId);
            b.Property(x => x.UserId).ValueGeneratedNever();
            b.Property(x => x.Failures).HasMaxLength(512);
            b.HasOne<IdentityUser<Guid>>()
                .WithOne()
                .HasForeignKey<AdminMfaThrottle>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
