using EStudy.Application.Common;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Infrastructure.Persistence;
using EStudy.Infrastructure.Persistence.SelfStudy;
using EStudy.Infrastructure.SelfStudy.Persistence;
using Microsoft.EntityFrameworkCore;
using SkiaSharp;

namespace EStudy.Infrastructure.SelfStudy.Profiles;

public sealed class LearnerAvatarStore(StudyDbContext db)
    : ILearnerAvatarStorage
{
    public const int MaxAvatarBytes = 2 * 1024 * 1024;
    private const int MaxAvatarPixels = 16 * 1024 * 1024;
    private const int AvatarThumbnailSize = 384;

    public Task<byte[]?> ReadAvatarAsync(Guid learner, CancellationToken ct) =>
        db.Set<LearnerAvatarRow>()
            .AsNoTracking()
            .Where(row => row.LearnerId == learner)
            .Select(row => row.Content)
            .SingleOrDefaultAsync(ct);

    public async Task UploadAvatarAsync(
        Guid learner,
        ChangeLearnerAvatarRequest change,
        string? contentType,
        long? length,
        Stream body,
        CancellationToken ct
    )
    {
        RequireAvatarAccount(learner, change);
        var thumbnail = await ReadAvatarThumbnailAsync(
            contentType,
            length,
            body,
            ct
        );
        await SaveAvatarAsync(learner, change.ExpectedRevision, thumbnail, ct);
    }

    internal static async Task<byte[]> ReadAvatarThumbnailAsync(
        string? contentType,
        long? length,
        Stream body,
        CancellationToken ct
    )
    {
        if (length > MaxAvatarBytes)
            throw AvatarTooLarge();
        var expected = contentType?.ToLowerInvariant() switch
        {
            "image/png" => SKEncodedImageFormat.Png,
            "image/jpeg" => SKEncodedImageFormat.Jpeg,
            "image/webp" => SKEncodedImageFormat.Webp,
            _ => throw InvalidAvatar(),
        };
        var buffer = new byte[MaxAvatarBytes + 1];
        var read = await body.ReadAtLeastAsync(
            buffer,
            buffer.Length,
            throwOnEndOfStream: false,
            cancellationToken: ct
        );
        if (read > MaxAvatarBytes)
            throw AvatarTooLarge();
        if (read == 0)
            throw InvalidAvatar();
        return EncodeAvatar(buffer, read, expected);
    }

    public Task RemoveAvatarAsync(
        Guid learner,
        ChangeLearnerAvatarRequest change,
        CancellationToken ct
    )
    {
        RequireAvatarAccount(learner, change);
        return SaveAvatarAsync(learner, change.ExpectedRevision, null, ct);
    }

    private async Task SaveAvatarAsync(
        Guid learner,
        Guid? revision,
        byte[]? content,
        CancellationToken ct
    )
    {
        await using var tx = await db.BeginLearnerUpdateAsync(learner, ct);
        var row = await db.Set<LearnerAvatarRow>().FindAsync([learner], ct);
        if (row?.Revision != revision)
            throw new UseCaseException(
                409,
                "academic.avatar_changed",
                "Ảnh đại diện đã thay đổi. Hãy tải lại trang."
            );
        if (content is null)
        {
            if (row is not null)
                db.Remove(row);
        }
        else if (row is null)
        {
            db.Add(
                new LearnerAvatarRow
                {
                    LearnerId = learner,
                    Revision = Guid.NewGuid(),
                    Content = content,
                }
            );
        }
        else
        {
            row.Content = content;
            row.Revision = Guid.NewGuid();
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private static byte[] EncodeAvatar(
        byte[] buffer,
        int length,
        SKEncodedImageFormat expected
    )
    {
        using var input = new MemoryStream(buffer, 0, length, writable: false);
        using var codec = SKCodec.Create(input);
        if (
            codec is null
            || codec.EncodedFormat != expected
            || codec.FrameCount > 1
        )
            throw InvalidAvatar();
        var (width, height) = (codec.Info.Width, codec.Info.Height);
        if (width < 1 || height < 1 || width > MaxAvatarPixels / height)
            throw new UseCaseException(
                400,
                "academic.avatar_dimensions",
                "Ảnh đại diện vượt quá 16 triệu điểm ảnh."
            );

        var info = new SKImageInfo(
            width,
            height,
            SKColorType.Rgba8888,
            SKAlphaType.Premul
        );
        using var pixels = new SKBitmap(info);
        if (codec.GetPixels(info, pixels.GetPixels()) != SKCodecResult.Success)
            throw InvalidAvatar();
        var scale = Math.Min(
            1d,
            (double)AvatarThumbnailSize / Math.Max(width, height)
        );
        var thumbnailSize = info.WithSize(
            Math.Max(1, (int)Math.Round(width * scale)),
            Math.Max(1, (int)Math.Round(height * scale))
        );
        using var thumbnail = pixels.Resize(
            thumbnailSize,
            new SKSamplingOptions(SKFilterMode.Linear)
        );
        using var encoded = thumbnail?.Encode(SKEncodedImageFormat.Png, 100)
            ?? throw InvalidAvatar();
        return encoded.ToArray();
    }

    private static void RequireAvatarAccount(
        Guid learner,
        ChangeLearnerAvatarRequest change
    )
    {
        if (change.ExpectedAccountId != learner)
            throw new UseCaseException(
                409,
                "academic.account_changed",
                "Tài khoản đã thay đổi. Hãy tải lại trang."
            );
    }

    private static UseCaseException InvalidAvatar() =>
        new(
            400,
            "academic.avatar_invalid",
            "Chọn ảnh JPG, PNG hoặc WebP tĩnh có nội dung hợp lệ."
        );

    private static UseCaseException AvatarTooLarge() =>
        new(
            413,
            "academic.avatar_too_large",
            "Ảnh đại diện phải từ 2 MB trở xuống."
        );
}
