using EStudy.Domain.Common;

namespace EStudy.Domain.Retention.Lexicon;

public sealed class DictionaryEntry
{
    private DictionaryEntry() { }

    public long Id { get; private set; }
    public string Headword { get; private set; } = null!;
    public string PartOfSpeech { get; private set; } = null!;
    public short Variant { get; private set; }
    public string? FamilyKey { get; private set; }
    public long? BaseEntryId { get; private set; }
    public string? IpaUk { get; private set; }
    public string? IpaUs { get; private set; }
    public long? AudioUkId { get; private set; }
    public long? AudioUsId { get; private set; }
    public string? PastSimple { get; private set; }
    public string? PastParticiple { get; private set; }
    public string? SourceNote { get; private set; }
    public string State { get; private set; } = null!;
    public Guid EditedBy { get; private set; }
    public byte[] Stamp { get; private set; } = null!;

    public static DictionaryEntry Create(
        Guid editor,
        string headword,
        string partOfSpeech,
        short variant
    )
    {
        if (editor == Guid.Empty || variant < 1)
            throw new DomainException(
                "lexicon.invalid_entry",
                "An editor and a positive variant are required."
            );
        return new DictionaryEntry
        {
            Headword = LexiconText.Require(headword, 140),
            PartOfSpeech = LexiconText
                .Require(partOfSpeech, 24)
                .ToLowerInvariant(),
            EditedBy = editor,
            Variant = variant,
            State = "Draft",
        };
    }

    public void SetDetails(
        Guid editor,
        string? familyKey,
        long? baseEntryId,
        string? pastSimple,
        string? pastParticiple,
        string? sourceNote
    )
    {
        RequireEditable(editor);
        if (baseEntryId is <= 0 || baseEntryId == Id)
            throw new DomainException(
                "lexicon.invalid_base",
                "Use a different existing entry as the root."
            );
        var past = LexiconText.Optional(pastSimple, 140);
        var participle = LexiconText.Optional(pastParticiple, 140);
        if (
            (past is null) != (participle is null)
            || (past is not null && PartOfSpeech != "verb")
        )
            throw new DomainException(
                "lexicon.invalid_verb",
                "Both past forms may only be supplied for a verb."
            );
        var family = LexiconText.Optional(familyKey, 140);
        SourceNote = LexiconText.Optional(sourceNote, 400);
        FamilyKey = family;
        BaseEntryId = baseEntryId;
        PastSimple = past;
        PastParticiple = participle;
        EditedBy = editor;
    }

    public void SetPronunciation(
        Guid editor,
        string? ipaUk,
        string? ipaUs,
        long? audioUkId,
        long? audioUsId
    )
    {
        RequireEditable(editor);
        if (audioUkId is <= 0 || audioUsId is <= 0)
            throw new DomainException(
                "lexicon.invalid_audio",
                "Expected audio asset identifiers."
            );
        var uk = LexiconText.Optional(ipaUk, 180);
        IpaUs = LexiconText.Optional(ipaUs, 180);
        IpaUk = uk;
        AudioUkId = audioUkId;
        AudioUsId = audioUsId;
        EditedBy = editor;
    }

    public void Publish(Guid editor, bool hasSense)
    {
        RequireEditable(editor);
        if (!hasSense)
            throw new DomainException(
                "lexicon.missing_sense",
                "Add at least one meaning before publication."
            );
        State = "Live";
        EditedBy = editor;
    }

    public void Hide(Guid editor)
    {
        if (editor == Guid.Empty || State != "Live")
            throw new DomainException(
                "lexicon.not_live",
                "Only published words can be hidden."
            );
        State = "Hidden";
        EditedBy = editor;
    }

    public void RequireEditable(Guid editor)
    {
        if (editor == Guid.Empty || State == "Live")
            throw new DomainException(
                "lexicon.not_editable",
                "Edit a draft or hide the word first."
            );
    }
}
