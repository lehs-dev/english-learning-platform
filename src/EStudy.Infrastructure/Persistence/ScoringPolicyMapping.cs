using EStudy.Domain.Learning;
using EStudy.Application.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class ScoringPolicyMapping
{
    internal static void ConfigureScoringPolicies(this ModelBuilder builder)
    {
        builder.Entity<ScoringPolicyVersion>(b =>
        {
            b.ToTable("PolicyVersions", "ops", t =>
            {
                t.HasCheckConstraint("CK_PolicyVersions_Schema", "[PolicyType] = 'GlobalScoringThreshold' AND [SchemaVersion] = 1 AND [VersionNumber] >= 1");
                t.HasCheckConstraint("CK_PolicyVersions_Threshold", "[PassThreshold] BETWEEN 0 AND 100");
                t.HasCheckConstraint("CK_PolicyVersions_Origin", "([VersionNumber] = 1 AND [CreatedBy] IS NULL AND [ApprovedBy] IS NULL AND [PassThreshold] = 80 AND [Status] IN ('Active','Retired')) OR ([VersionNumber] > 1 AND [CreatedBy] IS NOT NULL AND ([Status] = 'Draft' OR [ApprovedBy] IS NOT NULL))");
                t.HasCheckConstraint("CK_PolicyVersions_State", "([Status] = 'Draft' AND [ApprovedAt] IS NULL AND [ApprovedBy] IS NULL AND [EffectiveAt] IS NULL AND [RetiredAt] IS NULL) OR ([Status] = 'Approved' AND [ApprovedAt] >= [CreatedAt] AND [ApprovedAt] IS NOT NULL AND [EffectiveAt] IS NULL AND [RetiredAt] IS NULL) OR ([Status] = 'Active' AND [ApprovedAt] IS NOT NULL AND [EffectiveAt] IS NOT NULL AND [ApprovedAt] >= [CreatedAt] AND [EffectiveAt] >= [ApprovedAt] AND [RetiredAt] IS NULL) OR ([Status] = 'Retired' AND [ApprovedAt] IS NOT NULL AND [EffectiveAt] IS NOT NULL AND [RetiredAt] IS NOT NULL AND [ApprovedAt] >= [CreatedAt] AND [EffectiveAt] >= [ApprovedAt] AND [RetiredAt] >= [EffectiveAt])");
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.PolicyType).HasMaxLength(64).IsRequired();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            b.Property(x => x.PassThreshold).HasPrecision(9, 6);
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.HasIndex(x => new { x.PolicyType, x.VersionNumber }).IsUnique();
            b.HasIndex(x => x.PolicyType).IsUnique().HasFilter("[Status] = 'Active'");
        });
    }
}

internal static class ScoringPolicyLock
{
    internal static async Task AcquireAsync(StudyDbContext db, bool exclusive, CancellationToken ct)
    {
        var mode = exclusive ? "Exclusive" : "Shared";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource = N'EStudy:ScoringPolicy:Global', @LockMode = {mode},
                    @LockOwner = N'Transaction', @LockTimeout = 15000;
                IF @result < 0 THROW 51076, 'Could not lock the scoring policy.', 1;
                """, ct);
        }
        catch (SqlException ex) when (ex.Number == 51076)
        {
            throw new UseCaseException(409, "policy.busy", "Scoring policy is busy. Retry.");
        }
    }
}
