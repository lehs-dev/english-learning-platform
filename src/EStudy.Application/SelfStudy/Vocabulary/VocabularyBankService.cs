using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Profiles;
using EStudy.Domain.Retention;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;

namespace EStudy.Application.SelfStudy.Vocabulary;

public sealed class VocabularyBankService(
    IVocabularyWordSource vocabulary,
    ILearnerStudyProfileStore profiles,
    IVocabularyBankPersistence persistence,
    TimeProvider clock
) : IVocabularyBankCommands
{
    public async Task SaveBankAsync(
        Guid learnerId,
        SaveVocabularyBankRequest request,
        CancellationToken ct
    )
    {
        await using var transaction = await persistence.BeginAsync(
            learnerId,
            ct
        );
        var profile = await profiles.LoadAsync(learnerId, ct);
        LearnerStudyProfilePolicy.RequireOnboarded(profile);
        var words = await vocabulary.WordsAsync(ct);
        var byEntry = words
            .Where(word => word.EntryId.HasValue)
            .ToDictionary(word => word.EntryId!.Value);
        var cards = await persistence.ReadSavedCardsAsync(learnerId, ct);
        var savedIds = cards
            .Where(card => byEntry.ContainsKey(card.EntryId))
            .Select(card => byEntry[card.EntryId].Id)
            .ToHashSet();
        var byTerm = words.ToDictionary(
            word => word.En,
            StringComparer.OrdinalIgnoreCase
        );
        if (request.Saved is { } saved)
        {
            var selected = ResolveTerms(saved, 100, byTerm).ToArray();
            await UpdateCardsAsync(
                learnerId,
                words,
                selected,
                clock.GetUtcNow(),
                ct
            );
            if (profile.Bank.Count == 0)
                profile.BankMigrated = true;
            savedIds = selected.Select(word => word.Id).ToHashSet();
            profile.Sets = profile
                .Sets.Select(set =>
                    set with
                    {
                        Words = set
                            .Words.Where(term =>
                                byTerm.TryGetValue(term, out var word)
                                && savedIds.Contains(word.Id)
                            )
                            .ToArray(),
                    }
                )
                .ToArray();
        }
        if (request.CustomSets is { } sets)
        {
            if (
                sets.Length > 20
                || sets.Any(set =>
                    set is null
                    || !Guid.TryParse(set.Id, out _)
                    || string.IsNullOrWhiteSpace(set.Name)
                    || set.Name.Trim().Length > 50
                    || set.Words is null
                )
                || sets.Select(set => set.Id).Distinct().Count() != sets.Length
                || sets.Select(set => SearchKey(set.Name)).Distinct().Count()
                    != sets.Length
            )
                throw SelfStudyErrors.Invalid(
                    "Bộ từ cần tên riêng từ 1 đến 50 ký tự."
                );
            profile.Sets = sets.Select(set => new SavedVocabularySet(
                    set.Id,
                    set.Name.Trim(),
                    ResolveTerms(set.Words, 100, byTerm)
                        .Where(word => savedIds.Contains(word.Id))
                        .Select(word => word.En)
                        .ToArray()
                ))
                .ToArray();
        }
        if (request.DictionaryHistory is { } history)
            profile.DictionaryHistory = ResolveTerms(history, 20, byTerm)
                .Select(word => word.En)
                .ToArray();
        await profiles.StageAsync(learnerId, profile, ct);
        if (!await persistence.TrySaveAsync(ct))
            throw VocabularyBankErrors.Conflict();
        await transaction.CommitAsync(ct);
    }

    private static IEnumerable<VocabularyWord> ResolveTerms(
        string[] terms,
        int maximum,
        IReadOnlyDictionary<string, VocabularyWord> words
    )
    {
        if (
            terms.Length > maximum
            || terms.Any(term =>
                string.IsNullOrWhiteSpace(term) || !words.ContainsKey(term)
            )
        )
            throw SelfStudyErrors.Invalid("Danh sách từ chưa hợp lệ.");
        return terms.Select(term => words[term]).DistinctBy(word => word.Id);
    }

    private async Task UpdateCardsAsync(
        Guid learnerId,
        VocabularyWord[] catalog,
        VocabularyWord[] selected,
        DateTimeOffset now,
        CancellationToken ct
    )
    {
        var visible = catalog
            .Where(word => word.EntryId.HasValue)
            .Select(word => word.EntryId!.Value)
            .ToHashSet();
        var wanted = selected
            .Where(word => word.EntryId.HasValue)
            .Select(word => word.EntryId!.Value)
            .ToHashSet();
        var cards = await persistence.ReadCardsForUpdateAsync(learnerId, ct);
        var existing = cards
            .Where(card => visible.Contains(card.EntryId))
            .ToDictionary(card => card.EntryId);
        foreach (var card in existing.Values)
        {
            var suspend = !wanted.Contains(card.EntryId);
            if (card.IsSuspended != suspend)
                card.SetSuspended(suspend, Guid.NewGuid());
        }
        var missing = wanted.Except(existing.Keys).ToArray();
        if (missing.Length == 0)
            return;
        var entries = await persistence.ReadActiveEntriesAsync(missing, ct);
        if (entries.Length != missing.Length)
            throw VocabularyBankErrors.Conflict();
        foreach (var entry in entries)
            persistence.Add(
                LearnerVocabulary.Add(
                    Guid.NewGuid(),
                    learnerId,
                    entry,
                    Guid.NewGuid(),
                    now
                )
            );
    }
}
