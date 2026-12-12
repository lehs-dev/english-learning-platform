using System.Security.Cryptography;
using EStudy.Application.Common;

namespace EStudy.Application.Media;

public sealed record VerifiedMedia(string MimeType, long ByteLength, string ContentHash);

// A future approved adapter must validate the full format from bytes, not
// the filename, HTTP Content-Type or magic bytes alone. Null means invalid.
// No adapter is registered until P-14 provider/format decisions are approved.
public interface IMediaFormatInspector
{
    Task<string?> InspectAsync(Stream privateStaging, CancellationToken ct);
}

public static class MediaValidation
{
    // Only inspect a private, seekable, exclusively owned staging object.
    // Do not expose or persist it as Ready; storage/scanning are separate.
    // No implicit allowlist or size limit: supplied by approved server policy.
    public static async Task<VerifiedMedia> VerifyAsync(Stream privateStaging, string? declaredMime,
        long maxBytes, IReadOnlySet<string> allowedMimeTypes, IMediaFormatInspector inspector, CancellationToken ct)
    {
        if (maxBytes <= 0 || allowedMimeTypes.Count == 0)
            throw new UseCaseException(503, "media.policy_unavailable", "Media policy is not configured.");
        if (!privateStaging.CanRead || !privateStaging.CanSeek)
            throw new ArgumentException("A readable private staging stream is required.", nameof(privateStaging));
        privateStaging.Position = 0;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = new byte[81920];
        long count = 0;
        while (true)
        {
            var read = await privateStaging.ReadAsync(buffer.AsMemory(), ct);
            if (read == 0)
                break;
            if (read > maxBytes - count)
                throw new UseCaseException(413, "media.too_large", "Media exceeds the permitted size.");
            count += read;
            hash.AppendData(buffer, 0, read);
        }
        if (count == 0)
            throw new UseCaseException(400, "media.empty", "Media is empty.");
        privateStaging.Position = 0;
        var actual = await inspector.InspectAsync(privateStaging, ct);
        ct.ThrowIfCancellationRequested();
        if (actual is null || !allowedMimeTypes.Contains(actual) ||
            !string.Equals(actual, declaredMime, StringComparison.OrdinalIgnoreCase))
            throw new UseCaseException(415, "media.invalid_type", "Media format is not permitted or does not match the declared type.");
        privateStaging.Position = 0;
        return new VerifiedMedia(actual, count, Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant());
    }
}
