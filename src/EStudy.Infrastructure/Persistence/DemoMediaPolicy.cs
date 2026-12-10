using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using EStudy.Application.Common;
using EStudy.Application.Media;
using EStudy.Domain.Media;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace EStudy.Infrastructure.Persistence;

// Explicit operator-owned allowlist. The client cannot approve a hash, rights,
// provider or scanner outcome. The demo accepts only known local English assets.
internal sealed record ApprovedDemoMedia(string Hash, string Mime, string Evidence, string Attribution);
internal sealed class DemoMediaPolicy(IConfiguration config, IHostEnvironment environment, StudyDbContext db)
{
    internal const string License = "EStudy-Authored-Development-Demo";
    internal static readonly IReadOnlySet<string> Mimes = new HashSet<string>(StringComparer.Ordinal)
        { "video/webm", "audio/webm", "text/vtt", "text/plain" };
    internal static bool IsWebm(string? mime) => mime is "video/webm" or "audio/webm";
    internal bool Enabled
    {
        get
        {
            if (!environment.IsDevelopment() ||
                !string.Equals(config["DevelopmentMedia:Enabled"], "true", StringComparison.OrdinalIgnoreCase)) return false;
            var connection = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
            var host = connection.DataSource.Split(',')[0];
            if (host.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)) host = host[4..];
            return host is ("localhost" or "127.0.0.1") &&
                connection.InitialCatalog.StartsWith("EStudy", StringComparison.Ordinal);
        }
    }

    internal void RequireEnabled()
    {
        if (!Enabled) throw new UseCaseException(503, "media.policy_unavailable", "Development media is not enabled.");
    }

    internal ApprovedDemoMedia? Find(string hash, string mime)
    {
        if (!Enabled || !Mimes.Contains(mime)) return null;
        var matches = config.GetSection("DevelopmentMedia:Approved").GetChildren()
            .Where(row => string.Equals(row["Sha256"], hash, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matches.Length != 1) return null;
        var row = matches[0];
        var kind = row["RightsKind"];
        var evidence = row["Evidence"]?.Trim();
        var attribution = row["Attribution"]?.Trim();
        if (kind is not ("EStudyOwned" or "SyntheticFixture") || row["MimeType"] != mime ||
            row["LanguageCode"] != "en" || evidence is null || evidence.Length is < 1 or > 900 ||
            attribution is null || attribution.Length is < 1 or > 1000)
            return null;
        return new(hash, mime, kind + ": " + evidence, attribution);
    }

    internal bool IsApproved(MediaAsset asset) => asset.LicenseCode == License &&
        Find(asset.ContentHash, asset.MimeType) is { } approved &&
        approved.Evidence == asset.LicenseEvidence && approved.Attribution == asset.Attribution;

    internal async Task<(VerifiedMedia Verified, ApprovedDemoMedia Rights)> VerifyAsync(byte[] bytes, string? mime, CancellationToken ct)
    {
        RequireEnabled();
        if (mime is null || !Mimes.Contains(mime))
            throw new UseCaseException(415, "media.invalid_type", "Only approved WebM, WebVTT and plain text are supported.");
        var hash = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        var rights = Find(hash, mime) ??
            throw new UseCaseException(403, "media.rights_unapproved", "These exact bytes have no approved Development rights entry.");
        using var stream = new MemoryStream(bytes, writable: false);
        var verified = await MediaValidation.VerifyAsync(stream, mime, IsWebm(mime) ? PrivateMediaPayload.MaxBytes : 65536,
            Mimes, new DemoMediaInspector(mime), ct);
        return (verified, rights);
    }
}

// This is a trusted known-hash demo validation/scan, NOT a general malware
// scanner. Do not decode unapproved bytes. No external URLs, subtitles or
// network protocols are passed to FFmpeg.
internal sealed class DemoMediaInspector(string mime) : IMediaFormatInspector
{
    public async Task<string?> InspectAsync(Stream staging, CancellationToken ct)
    {
        if (DemoMediaPolicy.IsWebm(mime))
            return await DecodeWebmAsync(staging, mime == "audio/webm", ct) ? mime : null;
        using var memory = new MemoryStream();
        await staging.CopyToAsync(memory, ct);
        string text;
        try { text = new UTF8Encoding(false, true).GetString(memory.ToArray()); }
        catch (DecoderFallbackException) { return null; }
        if (text.Length == 0 || text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')) ||
            string.IsNullOrWhiteSpace(text)) return null;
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
        if (lines.Length < 4 || lines[0] != "WEBVTT" || lines[1].Length != 0) return false;
        var count = 0;
        long lastStart = -1;
        for (var i = 2; i < lines.Length;)
        {
            if (string.IsNullOrWhiteSpace(lines[i])) { i++; continue; }
            var stamps = lines[i++].Split(" --> ", StringSplitOptions.None);
            if (stamps.Length != 2 || !Timestamp(stamps[0], out var start) || !Timestamp(stamps[1], out var end) ||
                end <= start || start < lastStart || end > 600000) return false;
            lastStart = start;
            var content = 0;
            while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
            {
                if (lines[i].Contains('<') || lines[i].Contains('>') || lines[i].Contains("-->")) return false;
                content++; i++;
            }
            if (content == 0) return false;
            count++;
        }
        return count > 0;
    }

    private static bool Timestamp(string text, out long milliseconds)
    {
        milliseconds = 0;
        var match = Regex.Match(text, @"^(?:(\d{2}):)?([0-5]\d):([0-5]\d)\.(\d{3})$", RegexOptions.CultureInvariant);
        if (!match.Success) return false;
        int Part(int index) => match.Groups[index].Success ? int.Parse(match.Groups[index].Value, CultureInfo.InvariantCulture) : 0;
        milliseconds = ((Part(1) * 3600L + Part(2) * 60L + Part(3)) * 1000L) + Part(4);
        return true;
    }

    private static async Task<bool> DecodeWebmAsync(Stream staging, bool audio, CancellationToken ct)
    {
        // WebM EBML DocType in the bounded header. FFmpeg then decodes all
        // video/audio frames, with no network/file protocol and bounded time.
        var head = new byte[(int)Math.Min(4096, staging.Length)];
        await staging.ReadExactlyAsync(head.AsMemory(), ct);
        staging.Position = 0;
        if (head.Length < 12 || !head.AsSpan(0, 4).SequenceEqual(new byte[] { 0x1a, 0x45, 0xdf, 0xa3 }) ||
            head.AsSpan().IndexOf(new byte[] { 0x42, 0x82, 0x84, 0x77, 0x65, 0x62, 0x6d }) < 0) return false;
        using var process = new Process { StartInfo = new ProcessStartInfo("ffmpeg")
        {
            UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true,
            RedirectStandardError = true, CreateNoWindow = true
        }};
        string[] streams = audio ? ["-map", "0:a:0"] : ["-map", "0:v:0", "-map", "0:a?"];
        foreach (var arg in new[] { "-nostdin", "-hide_banner", "-loglevel", "error", "-xerror", "-err_detect", "explode",
            "-max_alloc", "67108864", "-threads", "1", "-protocol_whitelist", "pipe", "-f", "matroska,webm",
            "-i", "pipe:0" }.Concat(streams).Concat(["-threads", "1", "-f", "null", "-"]))
            process.StartInfo.ArgumentList.Add(arg);
        try { if (!process.Start()) throw Unavailable(); }
        catch (Win32Exception) { throw Unavailable(); }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            var output = process.StandardOutput.BaseStream.CopyToAsync(Stream.Null, deadline.Token);
            var error = process.StandardError.BaseStream.CopyToAsync(Stream.Null, deadline.Token);
            try { await staging.CopyToAsync(process.StandardInput.BaseStream, deadline.Token); }
            catch (IOException) { /* Decoder may reject input early; use exit status. */ }
            finally { process.StandardInput.Close(); }
            await process.WaitForExitAsync(deadline.Token);
            await Task.WhenAll(output, error);
            return process.ExitCode == 0;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw Unavailable(); }
        finally { if (!process.HasExited) process.Kill(entireProcessTree: true); }
    }

    private static UseCaseException Unavailable() => new(503, "media.scan_unavailable", "Trusted Development media decoder unavailable.");
}
