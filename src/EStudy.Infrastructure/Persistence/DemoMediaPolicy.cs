using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using EStudy.Application.Common;
using EStudy.Application.Media;
using EStudy.Domain.Media;
using EStudy.Infrastructure.AcademicDemo;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Persistence;

internal sealed record DemoMediaRights(string License, string Evidence, string Attribution);
internal sealed class DemoMediaPolicy(IConfiguration config, IHostEnvironment environment, StudyDbContext db)
{
    internal const string FixtureLicense = "EStudy-Authored-Development-Demo";
    private const string TeacherLicense = "EStudy-Teacher-Declaration-Demo";
    private const string TeacherEvidence = "Teacher declared the right to use this resource in the EStudy local demo.";
    internal static readonly IReadOnlySet<string> Mimes = new HashSet<string>(StringComparer.Ordinal)
        { "video/webm", "video/mp4", "audio/webm", "audio/mpeg", "audio/wav", "text/vtt", "text/plain" };
    internal static bool IsAv(string? mime) => mime is "video/webm" or "video/mp4" or "audio/webm" or "audio/mpeg" or "audio/wav";
    internal static int MaxBytes(string? mime) => IsAv(mime) ? PrivateMediaPayload.MaxBytes : 65536;
    internal static bool Matches(string mime, string expected) => Mimes.Contains(mime) && (mime == expected ||
        (expected is "video" or "audio" && mime.StartsWith(expected + "/", StringComparison.Ordinal)));
    private bool AllowsTeacherUploads => config.GetValue<bool>("DevelopmentMedia:AllowTeacherUploads");
    internal bool Enabled
    {
        get
        {
            if (!environment.IsDevelopment() ||
                !string.Equals(config["DevelopmentMedia:Enabled"], "true", StringComparison.OrdinalIgnoreCase))
                return false;
            var connection = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
            var host = connection.DataSource.Split(',')[0];
            if (host.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase))
                host = host[4..];
            return host is ("localhost" or "127.0.0.1") &&
                connection.InitialCatalog.StartsWith("EStudy", StringComparison.Ordinal);
        }
    }

    internal void RequireEnabled()
    {
        if (!Enabled)
            throw new UseCaseException(503, "media.policy_unavailable", "Development media is not enabled.");
    }

    private DemoMediaRights? FindFixture(string hash, string mime)
    {
        if (!Enabled || !Mimes.Contains(mime))
            return null;
        if (AcademicBootstrap.IsTarget(config) && AcademicBootstrap.BundledLessonMediaRights(hash, mime) is { } bundled)
            return bundled;
        var matches = config.GetSection("DevelopmentMedia:Approved").GetChildren()
            .Where(row => string.Equals(row["Sha256"], hash, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1)
            return null;
        var row = matches[0];
        var kind = row["RightsKind"];
        var evidence = row["Evidence"]?.Trim();
        var attribution = row["Attribution"]?.Trim();
        if (kind is not ("EStudyOwned" or "SyntheticFixture") || row["MimeType"] != mime ||
            row["LanguageCode"] != "en" || evidence is null || evidence.Length is < 1 or > 900 ||
            attribution is null || attribution.Length is < 1 or > 1000)
            return null;
        return new(FixtureLicense, kind + ": " + evidence, attribution);
    }

    internal DemoMediaRights RequireRights(string hash, string mime, MediaUploadRights declaration)
    {
        if (FindFixture(hash, mime) is { } approved)
            return approved;
        if (!AllowsTeacherUploads || !declaration.OwnsRights)
            throw new UseCaseException(403, "media.rights_unapproved", "Xác nhận bạn có quyền sử dụng tệp trong bản demo.");
        var attribution = declaration.Attribution?.Trim();
        if (attribution is not { Length: >= 1 and <= 160 } || attribution.Any(char.IsControl))
            throw new UseCaseException(400, "media.attribution_required", "Ghi nguồn học liệu từ 1 đến 160 ký tự.");
        return new(TeacherLicense, TeacherEvidence, attribution);
    }

    internal bool IsApproved(MediaAsset asset)
    {
        if (!Enabled || !Mimes.Contains(asset.MimeType))
            return false;
        if (asset.LicenseCode == TeacherLicense)
            return AllowsTeacherUploads && asset.LicenseEvidence == TeacherEvidence;
        return asset.LicenseCode == FixtureLicense && FindFixture(asset.ContentHash, asset.MimeType) is { } approved &&
            approved.Evidence == asset.LicenseEvidence && approved.Attribution == asset.Attribution;
    }

    internal Task<VerifiedMedia> VerifyAsync(Stream bytes, string? mime, bool decode, CancellationToken ct)
    {
        RequireEnabled();
        if (mime is null || !Mimes.Contains(mime))
            throw new UseCaseException(415, "media.invalid_type", "Dùng video MP4/WebM, âm thanh MP3/WAV/WebM hoặc tệp VTT/TXT.");
        bytes.Position = 0;
        return MediaValidation.VerifyAsync(bytes, mime, MaxBytes(mime), Mimes, new DemoMediaInspector(mime, decode), ct);
    }
}

// Format validation on a local demo. The decoder reads only bounded bytes over stdin.
internal sealed class DemoMediaInspector(string mime, bool decode) : IMediaFormatInspector
{
    private static readonly SemaphoreSlim Decoder = new(1, 1);

    public async Task<string?> InspectAsync(Stream staging, CancellationToken ct)
    {
        if (DemoMediaPolicy.IsAv(mime))
        {
            var head = new byte[(int)Math.Min(4096, staging.Length)];
            await staging.ReadExactlyAsync(head.AsMemory(), ct);
            staging.Position = 0;
            if (!MatchesHeader(head, mime))
                return null;
            return !decode || await DecodeAsync(staging, mime, ct) ? mime : null;
        }
        using var memory = new MemoryStream();
        await staging.CopyToAsync(memory, ct);
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(memory.ToArray());
        }
        catch (DecoderFallbackException) { return null; }
        if (text.Length == 0 || text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')) ||
            string.IsNullOrWhiteSpace(text))
            return null;
        return mime switch
        {
            "text/plain" => mime,
            "text/vtt" when ValidVtt(text) => mime,
            _ => null
        };
    }

    internal static bool ValidVtt(string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length < 4 || lines[0] != "WEBVTT" || lines[1].Length != 0)
            return false;
        var count = 0;
        long lastStart = -1;
        for (var i = 2; i < lines.Length;)
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                i++;
                continue;
            }
            var stamps = lines[i++].Split(" --> ", StringSplitOptions.None);
            if (stamps.Length != 2 || !Timestamp(stamps[0], out var start) || !Timestamp(stamps[1], out var end) ||
                end <= start || start < lastStart || end > 600000)
                return false;
            lastStart = start;
            var content = 0;
            while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
            {
                if (lines[i].Contains('<') || lines[i].Contains('>') || lines[i].Contains("-->"))
                    return false;
                content++;
                i++;
            }
            if (content == 0)
                return false;
            count++;
        }
        return count > 0;
    }

    private static bool Timestamp(string text, out long milliseconds)
    {
        milliseconds = 0;
        var match = Regex.Match(text, @"^(?:(\d{2}):)?([0-5]\d):([0-5]\d)\.(\d{3})$", RegexOptions.CultureInvariant);
        if (!match.Success)
            return false;
        int Part(int index) => match.Groups[index].Success ? int.Parse(match.Groups[index].Value, CultureInfo.InvariantCulture) : 0;
        milliseconds = ((Part(1) * 3600L + Part(2) * 60L + Part(3)) * 1000L) + Part(4);
        return true;
    }

    private static bool MatchesHeader(ReadOnlySpan<byte> head, string mime)
    {
        if (head.Length < 12)
            return false;
        return mime switch
        {
            "audio/webm" or "video/webm" => head[..4].SequenceEqual(new byte[] { 0x1a, 0x45, 0xdf, 0xa3 }) &&
                head.IndexOf(new byte[] { 0x42, 0x82, 0x84, 0x77, 0x65, 0x62, 0x6d }) >= 0,
            "video/mp4" => head.Slice(4, 4).SequenceEqual("ftyp"u8),
            "audio/wav" => head[..4].SequenceEqual("RIFF"u8) && head.Slice(8, 4).SequenceEqual("WAVE"u8),
            "audio/mpeg" => head[..3].SequenceEqual("ID3"u8) || (head[0] == 0xff && (head[1] & 0xe0) == 0xe0),
            _ => false
        };
    }

    private static async Task<bool> DecodeAsync(Stream staging, string mime, CancellationToken ct)
    {
        if (!await Decoder.WaitAsync(0, ct))
            throw Unavailable();
        try
        {
            if (mime != "video/mp4")
                return await DecodeCoreAsync(staging, mime, null, ct);

            // MP4 writers may put the seek index after the media data.
            // Give this demuxer a private seekable file with external data references disabled.
            var path = Path.Combine(Path.GetTempPath(), "estudy-media-" + Guid.NewGuid().ToString("N"));
            var options = new FileStreamOptions { Mode = FileMode.CreateNew, Access = FileAccess.Write, Options = FileOptions.Asynchronous };
            if (!OperatingSystem.IsWindows())
                options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
            var file = new FileStream(path, options);
            try
            {
                await using (file)
                    await staging.CopyToAsync(file, ct);
                return await DecodeCoreAsync(staging, mime, path, ct);
            }
            finally { File.Delete(path); }
        }
        finally { Decoder.Release(); }
    }

    private static async Task<bool> DecodeCoreAsync(Stream staging, string mime, string? filePath, CancellationToken ct)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo("ffmpeg")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        string[] input = mime switch
        {
            "video/mp4" => ["-f", "mov", "-c:v", "h264", "-enable_drefs", "0"],
            "audio/mpeg" => ["-f", "mp3"],
            "audio/wav" => ["-f", "wav"],
            _ => ["-f", "matroska,webm"]
        };
        string[] streams = mime.StartsWith("audio/", StringComparison.Ordinal)
            ? ["-map", "0:a:0"] : ["-map", "0:v:0", "-map", "0:a:0?"];
        foreach (var arg in new[] { "-nostdin", "-hide_banner", "-loglevel", "error", "-xerror", "-err_detect", "explode",
            "-max_alloc", "67108864", "-max_pixels", "8847360", "-threads", "1", "-protocol_whitelist", filePath is null ? "pipe" : "file" }
            .Concat(input).Concat(["-i", filePath ?? "pipe:0"]).Concat(streams).Concat(["-threads", "1", "-f", "null", "-"]))
            process.StartInfo.ArgumentList.Add(arg);
        try
        {
            if (!process.Start())
                throw Unavailable();
        }
        catch (Win32Exception) { throw Unavailable(); }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            var output = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null, deadline.Token);
            var error = process.StandardError.BaseStream.CopyToAsync(Stream.Null, deadline.Token);
            try
            {
                if (filePath is null)
                    await staging.CopyToAsync(process.StandardInput.BaseStream, deadline.Token);
            }
            catch (IOException) { /* Decoder may reject input early; use exit status. */ }
            finally { process.StandardInput.Close(); }
            await process.WaitForExitAsync(deadline.Token);
            await Task.WhenAll(output, error);
            return process.ExitCode == 0;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw Unavailable(); }
        finally { if (!process.HasExited) process.Kill(entireProcessTree: true); }
    }

    private static UseCaseException Unavailable() => new(503, "media.scan_unavailable", "Bộ kiểm tra media đang bận hoặc chưa sẵn sàng. Hãy thử lại.");
}
