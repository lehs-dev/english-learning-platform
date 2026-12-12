using EStudy.Application.SelfStudy.Catalog;
using EStudy.Domain.Common;
using EStudy.Domain.SelfStudy;
using static EStudy.Application.SelfStudy.Catalog.StudyCatalogPolicy;

namespace EStudy.Application.SelfStudy.Vocabulary;

public static class VocabularyPracticeFactory
{
    public static StudyQuestion Create(
        VocabularyWord word,
        IReadOnlyList<VocabularyWord> words,
        string mode
    )
    {
        var type = mode switch
        {
            "flash" => "confirm",
            "meaning" => "choice",
            "spell" => "text",
            "review" => "rating",
            _ => throw SelfStudyErrors.Invalid("Chế độ từ vựng chưa hợp lệ."),
        };
        string[]? options = null;
        if (mode == "meaning")
        {
            var ownMeanings = (word.Senses ?? [])
                .Select(sense => SearchKey(sense.Vi))
                .Append(SearchKey(word.Vi))
                .ToHashSet();
            var distractors = words
                .Where(other => other.Id != word.Id && other.Type == word.Type)
                .Concat(
                    words.Where(other =>
                        other.Id != word.Id && other.Type != word.Type
                    )
                )
                .Select(other => other.Vi)
                .Where(meaning => !ownMeanings.Contains(SearchKey(meaning)))
                .DistinctBy(SearchKey)
                .Take(3);
            options = distractors
                .Append(word.Vi)
                .OrderBy(meaning =>
                    StableIdentifier.Create($"vocab-choice:{word.Id}:{meaning}")
                )
                .ToArray();
        }
        return new(
            word.Id,
            type,
            mode == "spell" ? word.Vi : word.En,
            options,
            mode == "meaning" ? word.Vi : null,
            mode == "spell" ? [word.En] : null,
            word.En,
            word.En + " — " + word.Vi,
            word.Example,
            word.Trans ?? word.Vi,
            null,
            false,
            word.En,
            word.Vi,
            word.Ipa,
            false
        );
    }
}
