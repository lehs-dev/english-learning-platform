using EStudy.Domain.Retention.Lexicon;

namespace EStudy.Application.Retention.Lexicon;

public interface ILexiconStore
{
    Task<DictionaryEntry?> EntryAsync(long id, CancellationToken ct);
    Task<bool> HasSenseAsync(long entryId, CancellationToken ct);
    Task<bool> ContainsSenseAsync(
        long entryId,
        long senseId,
        CancellationToken ct
    );
    Task<bool> ReadyAudioAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<DictionaryWord>> LookupAsync(
        string headword,
        CancellationToken ct
    );
    Task<IReadOnlyList<SoundProjection>> SoundsAsync(
        string accent,
        CancellationToken ct
    );
    Task<string?> AudioLocationAsync(long assetId, CancellationToken ct);
    void Add(DictionaryEntry entry);
    void Add(WordSense sense);
    void Add(WordUsage usage);
    void Add(Affix affix);
    void Add(EntryAffix link);
    void Add(SpeechSound sound);
}
