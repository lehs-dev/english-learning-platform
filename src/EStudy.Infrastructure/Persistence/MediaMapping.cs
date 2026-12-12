using EStudy.Domain.Content;
using EStudy.Domain.Media;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.Persistence;

internal static class MediaMapping
{
    internal static void ConfigurePrivateMedia(this ModelBuilder model)
    {
        model.Entity<MediaAsset>(b =>
        {
            b.ToTable("MediaAssets", "content", t =>
            {
                t.HasCheckConstraint(
                    "CK_MediaAssets_Status",
                    "[Status] IN ('PendingScan','Ready','Quarantined')"
                );
                t.HasCheckConstraint(
                    "CK_MediaAssets_Length",
                    "[ByteLength] BETWEEN 1 AND 16777216"
                );
                t.HasCheckConstraint(
                    "CK_MediaAssets_Hash",
                    "LEN([ContentHash]) = 64 AND [ContentHash] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^0-9a-f]%'"
                );
                t.HasCheckConstraint(
                    "CK_MediaAssets_Rights",
                    "LEN([LicenseCode])>0 AND LEN([LicenseEvidence])>0 AND LEN([Attribution])>0 AND DATEPART(TZOFFSET,[RightsConfirmedAt])=0"
                );
            });
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.ObjectKey).HasMaxLength(450).IsRequired();
            b.HasIndex(x => x.ObjectKey).IsUnique();
            b.Property(x => x.ContentHash)
                .HasMaxLength(64)
                .IsUnicode(false)
                .IsRequired();
            b.Property(x => x.MimeType).HasMaxLength(128).IsRequired();
            b.Property(x => x.LicenseCode).HasMaxLength(128).IsRequired();
            b.Property(x => x.LicenseEvidence).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Attribution).HasMaxLength(1000).IsRequired();
            b.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            b.Property(x => x.Revision).IsConcurrencyToken();
            b.HasIndex(x => x.OwnerId);
            b.HasOne<IdentityUser<Guid>>()
                .WithMany()
                .HasForeignKey(x => x.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<VideoAttachment>(b =>
        {
            b.ToTable("VideoAttachments", "content", t =>
                t.HasCheckConstraint(
                    "CK_VideoAttachments_Distinct",
                    "[VideoAssetId] <> [CaptionsAssetId] AND [VideoAssetId] <> [TranscriptAssetId] AND [CaptionsAssetId] <> [TranscriptAssetId]"
                )
            );
            b.HasKey(x => x.BlockId);
            b.Property(x => x.BlockId).ValueGeneratedNever();
            b.HasOne<ContentBlock>()
                .WithOne(x => x.Video)
                .HasForeignKey<VideoAttachment>(x => x.BlockId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MediaAsset>()
                .WithMany()
                .HasForeignKey(x => x.VideoAssetId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MediaAsset>()
                .WithMany()
                .HasForeignKey(x => x.CaptionsAssetId)
                .OnDelete(DeleteBehavior.Restrict);
            b.HasOne<MediaAsset>()
                .WithMany()
                .HasForeignKey(x => x.TranscriptAssetId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        model.Entity<PrivateMediaPayload>(b =>
        {
            b.ToTable("PrivateMediaPayloads", "content", t =>
                t.HasCheckConstraint(
                    "CK_PrivateMediaPayloads_Length",
                    "DATALENGTH([Bytes]) BETWEEN 1 AND 16777216"
                )
            );
            b.HasKey(x => x.AssetId);
            b.Property(x => x.AssetId).ValueGeneratedNever();
            b.Property(x => x.Bytes)
                .HasColumnType("varbinary(max)")
                .IsRequired();
            b.HasOne<MediaAsset>()
                .WithOne()
                .HasForeignKey<PrivateMediaPayload>(x => x.AssetId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
