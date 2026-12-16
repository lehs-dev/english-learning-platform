using EStudy.Application.Common;
using EStudy.Domain.Media;

namespace EStudy.Application.Media;

public sealed class StudyMediaPolicy(
    IStudyMediaConfiguration configuration,
    IMediaVerifier verifier
)
{
    public const int MaxAudioVideoBytes = 16 * 1024 * 1024;
    public const string FixtureLicense = "EStudy-Authored-Development-Demo";
    private const string TeacherLicense = "EStudy-Teacher-Declaration-Demo";
    private const string TeacherEvidence =
        "Teacher declared the right to use this resource in the EStudy local demo.";
    public static readonly IReadOnlySet<string> Mimes = new HashSet<string>(
        StringComparer.Ordinal
    )
    {
        "video/webm",
        "video/mp4",
        "audio/webm",
        "audio/mpeg",
        "audio/wav",
        "text/vtt",
        "text/plain",
    };

    public static bool IsAv(string? mime) =>
        mime
            is "video/webm"
                or "video/mp4"
                or "audio/webm"
                or "audio/mpeg"
                or "audio/wav";

    public static int MaxBytes(string? mime) =>
        IsAv(mime) ? MaxAudioVideoBytes : 65536;

    public static bool Matches(string mime, string expected) =>
        Mimes.Contains(mime)
        && (
            mime == expected
            || (
                expected is "video" or "audio"
                && mime.StartsWith(expected + "/", StringComparison.Ordinal)
            )
        );

    public bool Enabled => configuration.Enabled;

    public void RequireEnabled()
    {
        if (!Enabled)
            throw new UseCaseException(
                503,
                "media.policy_unavailable",
                "Development media is not enabled."
            );
    }

    private MediaUsageRights? FindFixture(string hash, string mime)
    {
        if (!Enabled || !Mimes.Contains(mime))
            return null;
        if (configuration.FindBundledRights(hash, mime) is { } bundled)
            return bundled;
        var matches = configuration.FindConfiguredApprovals(hash);
        if (matches.Count != 1)
            return null;
        var row = matches[0];
        var kind = row.RightsKind;
        var evidence = row.Evidence?.Trim();
        var attribution = row.Attribution?.Trim();
        if (
            kind is not ("EStudyOwned" or "SyntheticFixture")
            || row.MimeType != mime
            || row.LanguageCode != "en"
            || evidence is null
            || evidence.Length is < 1 or > 900
            || attribution is null
            || attribution.Length is < 1 or > 1000
        )
            return null;
        return new(FixtureLicense, kind + ": " + evidence, attribution);
    }

    public MediaUsageRights RequireRights(
        string hash,
        string mime,
        MediaUploadRights declaration
    )
    {
        if (FindFixture(hash, mime) is { } approved)
            return approved;
        if (!configuration.AllowsTeacherUploads || !declaration.OwnsRights)
            throw new UseCaseException(
                403,
                "media.rights_unapproved",
                "Xác nhận bạn có quyền sử dụng tệp trong bản demo."
            );
        var attribution = declaration.Attribution?.Trim();
        if (
            attribution is not { Length: >= 1 and <= 160 }
            || attribution.Any(char.IsControl)
        )
            throw new UseCaseException(
                400,
                "media.attribution_required",
                "Ghi nguồn học liệu từ 1 đến 160 ký tự."
            );
        return new(TeacherLicense, TeacherEvidence, attribution);
    }

    public bool IsApproved(MediaAsset asset)
    {
        if (!Enabled || !Mimes.Contains(asset.MimeType))
            return false;
        if (asset.LicenseCode == TeacherLicense)
            return configuration.AllowsTeacherUploads
                && asset.LicenseEvidence == TeacherEvidence;
        return asset.LicenseCode == FixtureLicense
            && FindFixture(asset.ContentHash, asset.MimeType) is { } approved
            && approved.Evidence == asset.LicenseEvidence
            && approved.Attribution == asset.Attribution;
    }

    public Task<VerifiedMedia> VerifyAsync(
        Stream bytes,
        string? mime,
        bool decode,
        CancellationToken ct
    )
    {
        RequireEnabled();
        if (mime is null || !Mimes.Contains(mime))
            throw new UseCaseException(
                415,
                "media.invalid_type",
                "Dùng video MP4/WebM, âm thanh MP3/WAV/WebM hoặc tệp VTT/TXT."
            );
        bytes.Position = 0;
        return verifier.VerifyAsync(bytes, mime, decode, ct);
    }
}
