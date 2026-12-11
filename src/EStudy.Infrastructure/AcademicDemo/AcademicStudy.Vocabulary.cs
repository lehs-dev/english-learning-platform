using Microsoft.EntityFrameworkCore;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed partial class AcademicStudy
{
    public async Task<object> VocabularyOverviewAsync(Guid learner, CancellationToken ct)
    {
        var words = await vocabulary.WordsAsync(ct);
        var studied = (await db.Database.SqlQuery<string>($"""
            SELECT DISTINCT CONVERT(nvarchar(240), answer.[key]) AS [Value]
            FROM [academic].[Sessions] AS session
            CROSS APPLY OPENJSON(session.[Payload], '$.answers') AS answer
            WHERE session.[LearnerId] = {learner}
              AND JSON_VALUE(session.[Payload], '$.status') = N'Completed'
              AND JSON_VALUE(session.[Payload], '$.activity.module') = N'Vocabulary'
              AND (JSON_VALUE(answer.[value], '$.earned') = N'1'
                   OR JSON_VALUE(answer.[value], '$.value') IN (N'confirmed', N'Good', N'Easy'))
            """).ToArrayAsync(ct)).ToHashSet(StringComparer.Ordinal);

        object Count(IEnumerable<Word> subset)
        {
            var entries = subset.ToArray();
            return new { total = entries.Length, learned = entries.Count(word => studied.Contains(word.Id)) };
        }

        return new
        {
            total = words.Length,
            core = Count(AcademicVocabulary.InBank(words, "cot-loi")),
            advanced = Count(AcademicVocabulary.InBank(words, "nang-cao")),
            levels = new[] { "A1", "A2", "B1", "B2", "C1", "C2" }.ToDictionary(level => level,
                level => Count(words.Where(word => AcademicVocabulary.HasLevel(word, level)))),
            topics = words.Where(word => word.Topic is not null).GroupBy(word => word.Topic!)
                .ToDictionary(group => group.Key, group => Count(group))
        };
    }
}
