using EStudy.Application.Common;
using EStudy.Domain.Retention.Lexicon;

namespace EStudy.Application.Retention.Lexicon;

public sealed class LexiconService(
    IPlatformSession session,
    ILexiconStore store,
    TimeProvider clock
)
{
    public async Task<DictionaryEntry> CreateEntryAsync(
        Guid actorId,
        string headword,
        string partOfSpeech,
        short variant,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(actorId, "selfstudy.edit", ct);
        var entry = DictionaryEntry.Create(
            actorId,
            headword,
            partOfSpeech,
            variant
        );
        store.Add(entry);
        await session.SaveAsync(ct);
        await AuditAsync(
            actorId,
            "lexicon.create",
            "DictionaryEntry",
            entry.Id,
            ct
        );
        await tx.CommitAsync(ct);
        return entry;
    }

    public async Task<DictionaryEntry> EditAsync(
        Guid actorId,
        long entryId,
        byte[] stamp,
        EntryDetails details,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var entry = await RequireEntryAsync(
            actorId,
            entryId,
            "selfstudy.edit",
            ct
        );
        PlatformConcurrency.Check(entry.Stamp, stamp);
        entry.SetDetails(
            actorId,
            details.FamilyKey,
            details.BaseEntryId,
            details.PastSimple,
            details.PastParticiple,
            details.SourceNote
        );
        await RequireAudioAsync(details.AudioUkId, ct);
        await RequireAudioAsync(details.AudioUsId, ct);
        entry.SetPronunciation(
            actorId,
            details.IpaUk,
            details.IpaUs,
            details.AudioUkId,
            details.AudioUsId
        );
        await AuditAsync(
            actorId,
            "lexicon.edit",
            "DictionaryEntry",
            entryId,
            ct
        );
        await tx.CommitAsync(ct);
        return entry;
    }

    public async Task<WordSense> AddSenseAsync(
        Guid actorId,
        long entryId,
        short senseNo,
        byte cefr,
        string meaningVi,
        CancellationToken ct,
        string? explanationVi = null,
        string? definitionEn = null
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var entry = await RequireEntryAsync(
            actorId,
            entryId,
            "selfstudy.edit",
            ct
        );
        entry.RequireEditable(actorId);
        var sense = WordSense.Create(
            entryId,
            senseNo,
            cefr,
            meaningVi,
            explanationVi,
            definitionEn
        );
        store.Add(sense);
        await AuditAsync(
            actorId,
            "lexicon.add_sense",
            "DictionaryEntry",
            entryId,
            ct
        );
        await tx.CommitAsync(ct);
        return sense;
    }

    public async Task<WordUsage> AddUsageAsync(
        Guid actorId,
        long entryId,
        long senseId,
        string kind,
        string english,
        string? vietnamese,
        short position,
        long? relatedSenseId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var entry = await RequireEntryAsync(
            actorId,
            entryId,
            "selfstudy.edit",
            ct
        );
        entry.RequireEditable(actorId);
        if (!await store.ContainsSenseAsync(entryId, senseId, ct))
            throw new UseCaseException(
                404,
                "lexicon.sense_not_found",
                "The meaning does not belong to this entry."
            );
        var usage = WordUsage.Create(
            senseId,
            kind,
            english,
            vietnamese,
            position,
            relatedSenseId
        );
        store.Add(usage);
        await AuditAsync(
            actorId,
            "lexicon.add_usage",
            "DictionaryEntry",
            entryId,
            ct
        );
        await tx.CommitAsync(ct);
        return usage;
    }

    public async Task<Affix> CreateAffixAsync(
        Guid actorId,
        string kind,
        string form,
        string meaningVi,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(actorId, "selfstudy.edit", ct);
        var affix = Affix.Create(kind, form, meaningVi);
        store.Add(affix);
        await session.SaveAsync(ct);
        await AuditAsync(
            actorId,
            "lexicon.create_affix",
            "Affix",
            affix.Id,
            ct
        );
        await tx.CommitAsync(ct);
        return affix;
    }

    public async Task AttachAffixAsync(
        Guid actorId,
        long entryId,
        long affixId,
        short position,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var entry = await RequireEntryAsync(
            actorId,
            entryId,
            "selfstudy.edit",
            ct
        );
        entry.RequireEditable(actorId);
        store.Add(EntryAffix.Attach(entryId, affixId, position));
        await AuditAsync(
            actorId,
            "lexicon.attach_affix",
            "DictionaryEntry",
            entryId,
            ct
        );
        await tx.CommitAsync(ct);
    }

    public async Task<SpeechSound> CreateSoundAsync(
        Guid actorId,
        string accent,
        string symbol,
        string category,
        short row,
        short column,
        string? guideVi,
        long? audioId,
        long? exampleSenseId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(actorId, "selfstudy.publish", ct);
        await RequireAudioAsync(audioId, ct);
        var sound = SpeechSound.Create(
            accent,
            symbol,
            category,
            row,
            column,
            guideVi,
            audioId,
            exampleSenseId
        );
        store.Add(sound);
        await session.SaveAsync(ct);
        await AuditAsync(
            actorId,
            "lexicon.create_sound",
            "SpeechSound",
            sound.Id,
            ct
        );
        await tx.CommitAsync(ct);
        return sound;
    }

    public async Task<DictionaryEntry> PublishAsync(
        Guid actorId,
        long entryId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var entry = await RequireEntryAsync(
            actorId,
            entryId,
            "selfstudy.publish",
            ct
        );
        PlatformConcurrency.Check(entry.Stamp, stamp);
        await RequireAudioAsync(entry.AudioUkId, ct);
        await RequireAudioAsync(entry.AudioUsId, ct);
        entry.Publish(actorId, await store.HasSenseAsync(entryId, ct));
        await AuditAsync(
            actorId,
            "lexicon.publish",
            "DictionaryEntry",
            entryId,
            ct
        );
        await tx.CommitAsync(ct);
        return entry;
    }

    public async Task<DictionaryEntry> HideAsync(
        Guid actorId,
        long entryId,
        byte[] stamp,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        var entry = await RequireEntryAsync(
            actorId,
            entryId,
            "selfstudy.publish",
            ct
        );
        PlatformConcurrency.Check(entry.Stamp, stamp);
        entry.Hide(actorId);
        await AuditAsync(
            actorId,
            "lexicon.hide",
            "DictionaryEntry",
            entryId,
            ct
        );
        await tx.CommitAsync(ct);
        return entry;
    }

    public async Task<IReadOnlyList<DictionaryWord>> LookupAsync(
        Guid learnerId,
        string headword,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(learnerId, "study.learn", ct);
        var result = await store.LookupAsync(headword.Trim(), ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<IReadOnlyList<SoundProjection>> SoundsAsync(
        Guid learnerId,
        string accent,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(learnerId, "study.learn", ct);
        var result = await store.SoundsAsync(accent, ct);
        await tx.CommitAsync(ct);
        return result;
    }

    public async Task<string> ResolveAudioAsync(
        Guid learnerId,
        long audioId,
        CancellationToken ct
    )
    {
        await using var tx = await session.BeginAsync(ct);
        await session.RequireAsync(learnerId, "study.learn", ct);
        var location = await store.AudioLocationAsync(audioId, ct)
            ?? throw new UseCaseException(
                404,
                "lexicon.audio_unavailable",
                "Audio is no longer available."
            );
        await tx.CommitAsync(ct);
        return location;
    }

    private async Task<DictionaryEntry> RequireEntryAsync(
        Guid actorId,
        long entryId,
        string permission,
        CancellationToken ct
    )
    {
        await session.LockAsync($"lexicon:{entryId}", ct);
        await session.RequireAsync(actorId, permission, ct);
        return await store.EntryAsync(entryId, ct)
            ?? throw new UseCaseException(
                404,
                "lexicon.not_found",
                "Entry not found."
            );
    }

    private async Task RequireAudioAsync(long? id, CancellationToken ct)
    {
        if (id is long assetId && !await store.ReadyAudioAsync(assetId, ct))
            throw new UseCaseException(
                409,
                "lexicon.invalid_audio",
                "Choose an available audio file."
            );
    }

    private Task AuditAsync(
        Guid actorId,
        string action,
        string target,
        long id,
        CancellationToken ct
    )
    {
        session.Audit(
            actorId,
            action,
            target,
            id.ToString(),
            null,
            clock.GetUtcNow().UtcDateTime
        );
        return session.SaveAsync(ct);
    }
}
