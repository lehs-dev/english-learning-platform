using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using EStudy.Application.Common;
using EStudy.Application.Media;

namespace EStudy.Infrastructure.Media;

// Format validation on a local demo. The decoder reads only bounded bytes over stdin.
internal sealed class LocalMediaInspector(string mime, bool decode)
    : IMediaFormatInspector
{
    private static readonly SemaphoreSlim Decoder = new(1, 1);

    public async Task<string?> InspectAsync(
        Stream staging,
        CancellationToken ct
    )
    {
        if (StudyMediaPolicy.IsAv(mime))
        {
            var head = new byte[(int)Math.Min(4096, staging.Length)];
            await staging.ReadExactlyAsync(head.AsMemory(), ct);
            staging.Position = 0;
            if (!MatchesHeader(head, mime))
                return null;
            return !decode || await DecodeAsync(staging, mime, ct)
                ? mime
                : null;
        }
        using var memory = new MemoryStream();
        await staging.CopyToAsync(memory, ct);
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(memory.ToArray());
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
        if (
            text.Length == 0
            || text.Any(c =>
                char.IsControl(c) && c is not ('\r' or '\n' or '\t')
            )
            || string.IsNullOrWhiteSpace(text)
        )
            return null;
        return mime switch
        {
            "text/plain" => mime,
            "text/vtt" when ValidVtt(text) => mime,
            _ => null,
        };
    }

    internal static bool ValidVtt(string text)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Split('\n');
        if (lines.Length < 4 || lines[0] != "WEBVTT" || lines[1].Length != 0)
            return false;
        var count = 0;
        long lastStart = -1;
        for (var i = 2; i < lines.Length; )
        {
            if (string.IsNullOrWhiteSpace(lines[i]))
            {
                i++;
                continue;
            }
            var stamps = lines[i++].Split(" --> ", StringSplitOptions.None);
            if (
                stamps.Length != 2
                || !Timestamp(stamps[0], out var start)
                || !Timestamp(stamps[1], out var end)
                || end <= start
                || start < lastStart
                || end > 600000
            )
                return false;
            lastStart = start;
            var content = 0;
            while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
            {
                if (
                    lines[i].Contains('<')
                    || lines[i].Contains('>')
                    || lines[i].Contains("-->")
                )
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
        var match = Regex.Match(
            text,
            @"^(?:(\d{2}):)?([0-5]\d):([0-5]\d)\.(\d{3})$",
            RegexOptions.CultureInvariant
        );
        if (!match.Success)
            return false;
        int Part(int index) =>
            match.Groups[index].Success
                ? int.Parse(
                    match.Groups[index].Value,
                    CultureInfo.InvariantCulture
                )
                : 0;
        milliseconds =
            ((Part(1) * 3600L + Part(2) * 60L + Part(3)) * 1000L) + Part(4);
        return true;
    }

    private static bool MatchesHeader(ReadOnlySpan<byte> head, string mime)
    {
        if (head.Length < 12)
            return false;
        return mime switch
        {
            "audio/webm" or "video/webm" => head[..4]
                .SequenceEqual(new byte[] { 0x1a, 0x45, 0xdf, 0xa3 })
                && head.IndexOf(
                    new byte[] { 0x42, 0x82, 0x84, 0x77, 0x65, 0x62, 0x6d }
                ) >= 0,
            "video/mp4" => head.Slice(4, 4).SequenceEqual("ftyp"u8),
            "audio/wav" => head[..4].SequenceEqual("RIFF"u8)
                && head.Slice(8, 4).SequenceEqual("WAVE"u8),
            "audio/mpeg" => head[..3].SequenceEqual("ID3"u8)
                || (head[0] == 0xff && (head[1] & 0xe0) == 0xe0),
            _ => false,
        };
    }

    internal int? DurationMs { get; private set; }

    private async Task<bool> DecodeAsync(
        Stream staging,
        string mime,
        CancellationToken ct
    )
    {
        if (!await Decoder.WaitAsync(0, ct))
            throw Unavailable();
        try
        {
            if (mime != "video/mp4")
                return await DecodeCoreAsync(staging, mime, null, ct);

            // MP4 writers may put the seek index after the media data.
            // Give this demuxer a private seekable file with external data references disabled.
            var path = Path.Combine(
                Path.GetTempPath(),
                "estudy-media-" + Guid.NewGuid().ToString("N")
            );
            var options = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Options = FileOptions.Asynchronous,
            };
            if (!OperatingSystem.IsWindows())
                options.UnixCreateMode =
                    UnixFileMode.UserRead | UnixFileMode.UserWrite;
            var file = new FileStream(path, options);
            try
            {
                await using (file)
                    await staging.CopyToAsync(file, ct);
                return await DecodeCoreAsync(staging, mime, path, ct);
            }
            finally
            {
                File.Delete(path);
            }
        }
        finally
        {
            Decoder.Release();
        }
    }

    private async Task<bool> DecodeCoreAsync(
        Stream staging,
        string mime,
        string? filePath,
        CancellationToken ct
    )
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo("ffmpeg")
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            },
        };
        string[] input = mime switch
        {
            "video/mp4" => ["-f", "mov", "-c:v", "h264", "-enable_drefs", "0"],
            "audio/mpeg" => ["-f", "mp3"],
            "audio/wav" => ["-f", "wav"],
            _ => ["-f", "matroska,webm"],
        };
        string[] streams = mime.StartsWith("audio/", StringComparison.Ordinal)
            ? ["-map", "0:a:0"]
            : ["-map", "0:v:0", "-map", "0:a:0?"];
        foreach (
            var arg in new[]
            {
                "-nostdin",
                "-hide_banner",
                "-loglevel",
                "error",
                "-xerror",
                "-err_detect",
                "explode",
                "-max_alloc",
                "67108864",
                "-max_pixels",
                "8847360",
                "-threads",
                "1",
                "-protocol_whitelist",
                filePath is null ? "pipe" : "file",
            }
                .Concat(input)
                .Concat(["-i", filePath ?? "pipe:0"])
                .Concat(streams)
                .Concat([
                    "-progress",
                    "pipe:1",
                    "-threads",
                    "1",
                    "-f",
                    "null",
                    "-",
                ])
        )
            process.StartInfo.ArgumentList.Add(arg);
        try
        {
            if (!process.Start())
                throw Unavailable();
        }
        catch (Win32Exception)
        {
            throw Unavailable();
        }
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(
            ct
        );
        deadline.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            var output = process.StandardOutput.ReadToEndAsync(deadline.Token);
            var error = process.StandardError.BaseStream.CopyToAsync(
                Stream.Null,
                deadline.Token
            );
            try
            {
                if (filePath is null)
                    await staging.CopyToAsync(
                        process.StandardInput.BaseStream,
                        deadline.Token
                    );
            }
            catch (IOException)
            { /* Decoder may reject input early; use exit status. */
            }
            finally
            {
                process.StandardInput.Close();
            }
            await process.WaitForExitAsync(deadline.Token);
            await Task.WhenAll(output, error);
            if (process.ExitCode != 0)
                return false;
            foreach (var line in (await output).Split('\n'))
            {
                if (
                    line.StartsWith("out_time_us=", StringComparison.Ordinal)
                    && long.TryParse(
                        line.AsSpan(12),
                        CultureInfo.InvariantCulture,
                        out var us
                    )
                    && us is > 0 and <= 2147483647000L
                )
                    DurationMs = (int)((us + 999) / 1000);
            }
            return true;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw Unavailable();
        }
        finally
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
    }

    private static UseCaseException Unavailable() =>
        new(
            503,
            "media.scan_unavailable",
            "Bộ kiểm tra media đang bận hoặc chưa sẵn sàng. Hãy thử lại."
        );
}
