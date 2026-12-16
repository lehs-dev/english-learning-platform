namespace EStudy.Application.Speech;

public interface ISpeechSynthesizer
{
    Task<byte[]> SynthesizeAsync(
        SynthesizeSpeechRequest input,
        CancellationToken ct
    );
}
