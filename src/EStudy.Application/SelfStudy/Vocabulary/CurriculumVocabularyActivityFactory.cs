using EStudy.Domain.SelfStudy;

namespace EStudy.Application.SelfStudy.Vocabulary;

public static class CurriculumVocabularyActivityFactory
{
    public const string ActivityPrefix = "tu-vung/giao-trinh-";

    public static Guid ParseGroupId(StartStudySessionRequest request)
    {
        if (
            !Guid.TryParseExact(
                request.ActivityId[ActivityPrefix.Length..],
                "D",
                out var groupId
            ) || request.Mode is not ("flash" or "meaning" or "spell")
        )
            throw SelfStudyErrors.Missing();
        return groupId;
    }

    public static StudyActivityDefinition Create(
        CurriculumVocabularyResponse group,
        string mode
    )
    {
        var meanings = group
            .Words.Select(word => word.Meaning)
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        if (mode == "meaning" && meanings.Length < 2)
            throw SelfStudyErrors.Invalid(
                "Nhóm này có thể học bằng thẻ hoặc gõ từ."
            );
        var items = group
            .Words.Select(word =>
            {
                var id = word.Id.ToString("D");
                return mode switch
                {
                    "flash" => new StudyQuestion(
                        id,
                        "confirm",
                        word.DisplayTerm,
                        null,
                        null,
                        null,
                        word.DisplayTerm,
                        null,
                        word.Example,
                        null,
                        null,
                        false,
                        null,
                        word.Meaning,
                        word.Ipa,
                        true
                    ),
                    "meaning" => new StudyQuestion(
                        id,
                        "choice",
                        $"Chọn nghĩa của “{word.DisplayTerm}”",
                        meanings,
                        word.Meaning,
                        null,
                        word.DisplayTerm,
                        null,
                        null,
                        word.Example,
                        null,
                        false,
                        null,
                        null,
                        word.Ipa,
                        false
                    ),
                    _ => new StudyQuestion(
                        id,
                        "text",
                        $"Gõ từ tiếng Anh: {word.Meaning}",
                        null,
                        null,
                        [word.DisplayTerm],
                        null,
                        null,
                        null,
                        word.Example,
                        null,
                        false,
                        null,
                        null,
                        null,
                        false
                    ),
                };
            })
            .ToArray();
        return new(
            group.Id,
            group.Id,
            "Vocabulary",
            group.Title,
            group.Level,
            mode,
            1,
            items
        );
    }
}
