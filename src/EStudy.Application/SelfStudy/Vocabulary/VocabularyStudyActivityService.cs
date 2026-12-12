using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Domain.SelfStudy;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;

namespace EStudy.Application.SelfStudy.Vocabulary;

public sealed class VocabularyStudyActivityService(
    IVocabularyActivityCatalog catalog,
    IVocabularyWordSource vocabulary,
    IVocabularyBankPersistence bank
)
{
    public async Task<StudyActivityDefinition> ResolveAsync(
        Guid learnerId,
        StartStudySessionRequest request,
        LearnerStudyProfile profile,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var template = catalog.FindTemplate(request.Mode)
            ?? throw SelfStudyErrors.Missing();
        if (request.WordIds is not { Length: > 0 and <= 100 })
            throw SelfStudyErrors.Missing();
        var requested = request.WordIds.ToHashSet();
        var words = await vocabulary.WordsAsync(ct);
        var byId = words.ToDictionary(word => word.Id);
        if (
            requested.Any(string.IsNullOrWhiteSpace)
            || !requested.All(byId.ContainsKey)
        )
            throw SelfStudyErrors.Invalid("Có từ không thuộc kho học liệu.");
        var source = request.ActivityId.Split('/')[1];
        var byEntry = source is "review" or "saved"
            ? words
                .Where(word => word.EntryId.HasValue)
                .ToDictionary(word => word.EntryId!.Value)
            : [];
        var savedCards = source is "review" or "saved"
            ? await bank.ReadSavedCardsAsync(learnerId, ct)
            : [];
        var saved = savedCards
            .Where(card => byEntry.ContainsKey(card.EntryId))
            .Select(card => (Word: byEntry[card.EntryId], Card: card))
            .ToArray();
        IEnumerable<string> allowed = source switch
        {
            "review" when request.Mode == "review" => saved
                .Where(pair => pair.Card.DueAt <= now)
                .Select(pair => pair.Word.Id),
            _ when request.Mode == "review" => [],
            "saved" => saved.Select(pair => pair.Word.Id),
            _ when source.StartsWith("set-", StringComparison.Ordinal) => words
                .Where(word =>
                    profile.Sets.Any(set =>
                        "set-" + set.Id == source && set.Words.Contains(word.En)
                    )
                )
                .Select(word => word.Id),
            _ when source.Length > 0 => VocabularyCatalogPolicy
                .InBank(words, source)
                .Select(word => word.Id),
            _ => [],
        };
        if (!requested.IsSubsetOf(allowed.ToHashSet()))
            throw SelfStudyErrors.Invalid(
                "Danh sách từ đã thay đổi. Hãy tải lại và chọn bài ôn."
            );
        var authoredItems = template
            .Items.Where(item =>
                requested.Contains(item.Id)
                && catalog.OriginalWords.TryGetValue(item.Id, out var original)
                && byId[item.Id] is var current
                && current.Vi == original.Vi
                && current.Ipa == original.Ipa
                && current.Example == original.Example
                && current.Trans == original.Trans
            )
            .ToArray();
        var authoredIds = authoredItems.Select(item => item.Id).ToHashSet();
        var items = authoredItems
            .Concat(
                words
                    .Where(word =>
                        requested.Contains(word.Id)
                        && !authoredIds.Contains(word.Id)
                    )
                    .Select(word =>
                        VocabularyPracticeFactory.Create(
                            word,
                            words,
                            request.Mode
                        )
                    )
            )
            .ToArray();
        return template with
        {
            Id = request.ActivityId,
            CompletionKey = StudyKey(request.ActivityId),
            Items = items,
        };
    }
}
