using EStudy.Application.Common;
using EStudy.Application.Media;
using EStudy.Domain.Media;
using EStudy.Infrastructure.AcademicDemo;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Persistence;

internal sealed class DemoMediaPolicy(
    IConfiguration config,
    IHostEnvironment environment,
    StudyDbContext db
)
{
    internal const string FixtureLicense = "EStudy-Authored-Development-Demo";
    private const string TeacherLicense = "EStudy-Teacher-Declaration-Demo";
    private const string TeacherEvidence =
        "Teacher declared the right to use this resource in the EStudy local demo.";
    internal static readonly IReadOnlySet<string> Mimes = new HashSet<string>(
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

    internal static bool IsAv(string? mime) =>
        mime
            is "video/webm"
                or "video/mp4"
                or "audio/webm"
                or "audio/mpeg"
                or "audio/wav";

    internal static int MaxBytes(string? mime) =>
        IsAv(mime) ? PrivateMediaPayload.MaxBytes : 65536;

    internal static bool Matches(string mime, string expected) =>
        Mimes.Contains(mime)
        && (
            mime == expected
            || (
                expected is "video" or "audio"
                && mime.StartsWith(expected + "/", StringComparison.Ordinal)
            )
        );

    private bool AllowsTeacherUploads =>
        config.GetValue<bool>("DevelopmentMedia:AllowTeacherUploads");
    internal bool Enabled
    {
        get
        {
            if (
                !environment.IsDevelopment()
                || !string.Equals(
                    config["DevelopmentMedia:Enabled"],
                    "true",
                    StringComparison.OrdinalIgnoreCase
                )
            )
                return false;
            var connection = new SqlConnectionStringBuilder(
                db.Database.GetConnectionString()
            );
            var host = connection.DataSource.Split(',')[0];
            if (host.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
                host = host[4..];
            return host is ("localhost" or "127.0.0.1")
                && connection.InitialCatalog.StartsWith(
                    "EStudy",
                    StringComparison.Ordinal
                );
        }
    }

    internal void RequireEnabled()
    {
        if (!Enabled)
            throw new UseCaseException(
                503,
                "media.policy_unavailable",
                "Development media is not enabled."
            );
    }

    private DemoMediaRights? FindFixture(string hash, string mime)
    {
        if (!Enabled || !Mimes.Contains(mime))
            return null;
        if (
            AcademicBootstrap.IsTarget(config)
            && PublishedLessonSeed.BundledLessonMediaRights(hash, mime)
                is { } bundled
        )
            return bundled;
        var matches = config
            .GetSection("DevelopmentMedia:Approved")
            .GetChildren()
            .Where(row =>
                string.Equals(
                    row["Sha256"],
                    hash,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .ToArray();
        if (matches.Length != 1)
            return null;
        var row = matches[0];
        var kind = row["RightsKind"];
        var evidence = row["Evidence"]?.Trim();
        var attribution = row["Attribution"]?.Trim();
        if (
            kind is not ("EStudyOwned" or "SyntheticFixture")
            || row["MimeType"] != mime
            || row["LanguageCode"] != "en"
            || evidence is null
            || evidence.Length is < 1 or > 900
            || attribution is null
            || attribution.Length is < 1 or > 1000
        )
            return null;
        return new(FixtureLicense, kind + ": " + evidence, attribution);
    }

    internal DemoMediaRights RequireRights(
        string hash,
        string mime,
        MediaUploadRights declaration
    )
    {
        if (FindFixture(hash, mime) is { } approved)
            return approved;
        if (!AllowsTeacherUploads || !declaration.OwnsRights)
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

    internal bool IsApproved(MediaAsset asset)
    {
        if (!Enabled || !Mimes.Contains(asset.MimeType))
            return false;
        if (asset.LicenseCode == TeacherLicense)
            return AllowsTeacherUploads
                && asset.LicenseEvidence == TeacherEvidence;
        return asset.LicenseCode == FixtureLicense
            && FindFixture(asset.ContentHash, asset.MimeType) is { } approved
            && approved.Evidence == asset.LicenseEvidence
            && approved.Attribution == asset.Attribution;
    }

    internal Task<VerifiedMedia> VerifyAsync(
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
        return MediaValidation.VerifyAsync(
            bytes,
            mime,
            MaxBytes(mime),
            Mimes,
            new DemoMediaInspector(mime, decode),
            ct
        );
    }
}
