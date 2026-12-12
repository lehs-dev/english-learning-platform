using EStudy.Application.SelfStudy;
using EStudy.Application.SelfStudy.Catalog;
using EStudy.Application.SelfStudy.Vocabulary;
using EStudy.Domain.Retention;
using EStudy.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EStudy.Infrastructure.SelfStudy.Vocabulary;

public sealed class VocabularyBankQueries(
    StudyDbContext db,
    IVocabularyWordSource vocabulary,
    IVocabularyBankPersistence bank
) : IVocabularyBankQueries
{
    public async Task<object> VocabularyOverviewAsync(
        Guid learner,
        CancellationToken ct
    )
    {
        var words = await vocabulary.WordsAsync(ct);
        var studied = (
            await db
                .Database.SqlQuery<string>(
                    $"""
                    SELECT DISTINCT CONVERT(nvarchar(240), answer.[key]) AS [Value]
                    FROM [academic].[Sessions] AS session
                    CROSS APPLY OPENJSON(session.[Payload], '$.answers') AS answer
                    WHERE session.[LearnerId] = {learner}
                      AND JSON_VALUE(session.[Payload], '$.status') = N'Completed'
                      AND JSON_VALUE(session.[Payload], '$.activity.module') = N'Vocabulary'
                      AND (JSON_VALUE(answer.[value], '$.earned') = N'1'
                           OR JSON_VALUE(answer.[value], '$.value') IN (N'confirmed', N'Good', N'Easy'))
                    """
                )
                .ToArrayAsync(ct)
        ).ToHashSet(StringComparer.Ordinal);

        object Count(IEnumerable<VocabularyWord> subset)
        {
            var entries = subset.ToArray();
            return new
            {
                total = entries.Length,
                learned = entries.Count(word => studied.Contains(word.Id)),
            };
        }

        return new
        {
            total = words.Length,
            core = Count(VocabularyCatalogPolicy.InBank(words, "cot-loi")),
            advanced = Count(VocabularyCatalogPolicy.InBank(words, "nang-cao")),
            levels = new[] { "A1", "A2", "B1", "B2", "C1", "C2" }.ToDictionary(
                level => level,
                level =>
                    Count(
                        words.Where(word =>
                            VocabularyCatalogPolicy.HasLevel(word, level)
                        )
                    )
            ),
            topics = words
                .Where(word => word.Topic is not null)
                .GroupBy(word => word.Topic!)
                .ToDictionary(group => group.Key, group => Count(group)),
        };
    }

    internal async Task<(
        VocabularyWord[] Words,
        (VocabularyWord Word, LearnerVocabulary Card)[] Saved
    )> SnapshotAsync(Guid learner, CancellationToken ct)
    {
        var words = await vocabulary.WordsAsync(ct);
        return (words, await SavedBankAsync(learner, words, ct));
    }

    private async Task<(
        VocabularyWord Word,
        LearnerVocabulary Card
    )[]> SavedBankAsync(
        Guid learner,
        VocabularyWord[] words,
        CancellationToken ct
    )
    {
        var byEntry = words
            .Where(word => word.EntryId.HasValue)
            .ToDictionary(word => word.EntryId!.Value);
        var cards = await bank.ReadSavedCardsAsync(learner, ct);
        return cards
            .Where(card => byEntry.ContainsKey(card.EntryId))
            .Select(card => (byEntry[card.EntryId], card))
            .ToArray();
    }
}
