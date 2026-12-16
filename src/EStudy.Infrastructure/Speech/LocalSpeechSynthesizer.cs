using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using EStudy.Application.Common;
using EStudy.Application.Speech;

namespace EStudy.Infrastructure.Speech;

public sealed class LocalSpeechSynthesizer : ISpeechSynthesizer
{
    public async Task<byte[]> SynthesizeAsync(
        SynthesizeSpeechRequest input,
        CancellationToken ct
    )
    {
        var phrase = input.Text?.Trim();
        if (
            phrase is not { Length: > 0 and <= 2000 }
            || input.Accent is not ("en-GB" or "en-US")
        )
            throw new UseCaseException(
                400,
                "academic.invalid_speech",
                "Cần văn bản từ 1 đến 2.000 ký tự và chọn giọng Anh–Anh hoặc Anh–Mỹ."
            );

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(
            ct
        );
        deadline.CancelAfter(TimeSpan.FromSeconds(8));
        var output = Path.GetTempFileName();
        try
        {
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo("espeak-ng")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardError = true,
                    StandardInputEncoding = new UTF8Encoding(false),
                },
            };
            foreach (
                var argument in new[]
                {
                    "--stdin",
                    "-b",
                    "1",
                    "-v",
                    input.Accent.ToLowerInvariant(),
                    "-w",
                    output,
                }
            )
                process.StartInfo.ArgumentList.Add(argument);
            if (!process.Start())
                throw Unavailable();
            try
            {
                var drainErrors = process.StandardError.BaseStream.CopyToAsync(
                    Stream.Null,
                    deadline.Token
                );
                await process.StandardInput.WriteAsync(
                    phrase.AsMemory(),
                    deadline.Token
                );
                process.StandardInput.Close();
                await process.WaitForExitAsync(deadline.Token);
                await drainErrors;
                if (process.ExitCode != 0 || new FileInfo(output).Length <= 44)
                    throw Unavailable();
                return await File.ReadAllBytesAsync(output, deadline.Token);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill();
                    await process.WaitForExitAsync();
                }
            }
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw Unavailable();
        }
        catch (Win32Exception)
        {
            throw Unavailable();
        }
        catch (IOException)
        {
            throw Unavailable();
        }
        finally
        {
            File.Delete(output);
        }
    }

    private static UseCaseException Unavailable() =>
        new(
            503,
            "academic.speech_unavailable",
            "Chưa phát được giọng tổng hợp EStudy. Hãy thử lại."
        );
}
