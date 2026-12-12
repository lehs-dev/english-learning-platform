using System.Globalization;
using System.Text;
using EStudy.Domain.Common;

namespace EStudy.Domain.Retention;

// One immutable semantic identity per sense, shared by UC-10 and UC-12.
// Creation is for a trusted, rights-reviewed importer, never a learner request.
public sealed class VocabularyEntry
{
    private VocabularyEntry() { }

    public Guid Id { get; private set; }
    public string LanguageCode { get; private set; } = null!;
    public string NormalizedTerm { get; private set; } = null!;
    public string SenseKey { get; private set; } = null!;
    public string DisplayTerm { get; private set; } = null!;
    public string Meaning { get; private set; } = null!;
    public string? PartOfSpeech { get; private set; }
    public string? Ipa { get; private set; }
    public string? Example { get; private set; }
    public string Source { get; private set; } = null!;
    public string LicenseCode { get; private set; } = null!;
    public string Attribution { get; private set; } = null!;
    public string LicenseEvidence { get; private set; } = null!;
    public string? AudioUrl { get; private set; }
    public string? AudioAccent { get; private set; }
    public string? AudioSource { get; private set; }
    public string? AudioLicenseCode { get; private set; }
    public string? AudioAttribution { get; private set; }
    public string? AudioLicenseEvidence { get; private set; }
    public DateTimeOffset? RetiredAt { get; private set; }
    public Guid Rev { get; private set; }

    public static VocabularyEntry Create(
        Guid id,
        string languageCode,
        string senseKey,
        string term,
        string meaning,
        string source,
        string licenseCode,
        string attribution,
        string licenseEvidence,
        Guid revision,
        string? ipa = null,
        string? partOfSpeech = null,
        string? example = null,
        string? audioUrl = null,
        string? audioAccent = null,
        string? audioSource = null,
        string? audioLicenseCode = null,
        string? audioAttribution = null,
        string? audioLicenseEvidence = null
    )
    {
        if (id == Guid.Empty || revision == Guid.Empty)
            throw new DomainException(
                "retention.invalid_identity",
                "Entry identity and revision are required."
            );
        var displayTerm = Required(term, 200, "term");
        var normalized = NormalizeTerm(displayTerm);
        var language = Required(languageCode, 16, "language")
            .ToLowerInvariant();
        if (language.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-'))
            throw new DomainException(
                "retention.invalid_language",
                "Language code is invalid."
            );
        if (audioUrl is not null)
        {
            audioUrl = Required(audioUrl, 1000, "audio_url");
            const string mediaPrefix = "/api/v1/media/";
            if (
                !audioUrl.StartsWith(mediaPrefix, StringComparison.Ordinal)
                || !Guid.TryParseExact(
                    audioUrl[mediaPrefix.Length..],
                    "D",
                    out var assetId
                )
                || assetId == Guid.Empty
            )
                throw new DomainException(
                    "retention.invalid_audio_url",
                    "Audio must reference an approved same-origin media asset."
                );
            audioSource = Required(audioSource, 1000, "audio_source");
            audioLicenseCode = Required(audioLicenseCode, 128, "audio_license");
            audioAttribution = Required(
                audioAttribution,
                1000,
                "audio_attribution"
            );
            audioLicenseEvidence = Required(
                audioLicenseEvidence,
                1000,
                "audio_license_evidence"
            );
            audioAccent = Required(audioAccent, 32, "audio_accent");
        }
        else if (
            audioAccent is not null
            || audioSource is not null
            || audioLicenseCode is not null
            || audioAttribution is not null
            || audioLicenseEvidence is not null
        )
            throw new DomainException(
                "retention.invalid_audio_metadata",
                "Audio metadata requires an audio asset."
            );

        return new VocabularyEntry
        {
            Id = id,
            Rev = revision,
            LanguageCode = language,
            SenseKey = Required(senseKey, 128, "sense_key"),
            DisplayTerm = displayTerm,
            NormalizedTerm = normalized,
            Meaning = Required(meaning, 2000, "meaning"),
            Source = Required(source, 1000, "source"),
            LicenseCode = Required(licenseCode, 128, "license"),
            Attribution = Required(attribution, 1000, "attribution"),
            LicenseEvidence = Required(
                licenseEvidence,
                1000,
                "license_evidence"
            ),
            Ipa = Optional(ipa, 200, "ipa"),
            PartOfSpeech = Optional(partOfSpeech, 32, "part_of_speech"),
            Example = Optional(example, 2000, "example"),
            AudioUrl = audioUrl,
            AudioAccent = Optional(audioAccent, 32, "audio_accent"),
            AudioSource = audioSource,
            AudioLicenseCode = audioLicenseCode,
            AudioAttribution = audioAttribution,
            AudioLicenseEvidence = audioLicenseEvidence,
        };
    }

    public static string NormalizeTerm(string term)
    {
        if (term.Length > 200 || term.Any(char.IsSurrogate))
            throw new DomainException(
                "retention.invalid_term",
                "Invalid vocabulary term."
            );
        var trimmed = Required(term, 200, "term");
        var normalized = string.Join(
                ' ',
                trimmed
                    .Normalize(NormalizationForm.FormC)
                    .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            )
            .ToLowerInvariant();
        if (
            normalized.Length is < 1 or > 200
            || !normalized.Any(char.IsLetter)
            || normalized.Any(c =>
                !char.IsLetterOrDigit(c)
                && CharUnicodeInfo.GetUnicodeCategory(c)
                    is not (
                        UnicodeCategory.NonSpacingMark
                        or UnicodeCategory.SpacingCombiningMark
                    )
                && c is not (' ' or '\'' or '’' or '-')
            )
        )
            throw new DomainException(
                "retention.invalid_term",
                "Invalid vocabulary term."
            );
        return normalized;
    }

    public void ReviseDefinition(
        string meaning,
        string? ipa,
        string? partOfSpeech,
        string? example,
        Guid revision
    )
    {
        if (revision == Guid.Empty)
            throw new DomainException(
                "retention.invalid_identity",
                "Entry revision is required."
            );
        var nextMeaning = Required(meaning, 2000, "meaning");
        var nextIpa = Optional(ipa, 200, "ipa");
        var nextPartOfSpeech = Optional(partOfSpeech, 32, "part_of_speech");
        var nextExample = Optional(example, 2000, "example");
        Meaning = nextMeaning;
        Ipa = nextIpa;
        PartOfSpeech = nextPartOfSpeech;
        Example = nextExample;
        Rev = revision;
    }

    private static string Required(string? value, int maxLength, string field)
    {
        var trimmed = value?.Trim();
        if (
            string.IsNullOrEmpty(trimmed)
            || trimmed.Length > maxLength
            || trimmed.Any(char.IsControl)
        )
            throw new DomainException(
                "retention.invalid_" + field,
                "Invalid or missing vocabulary " + field + "."
            );
        return trimmed;
    }

    private static string? Optional(
        string? value,
        int maxLength,
        string field
    ) => value is null ? null : Required(value, maxLength, field);
}
