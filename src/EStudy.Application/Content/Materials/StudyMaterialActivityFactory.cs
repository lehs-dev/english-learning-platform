using System.Text.RegularExpressions;
using EStudy.Domain.SelfStudy;
using EStudy.Domain.SelfStudy.Materials;

namespace EStudy.Application.Content.Materials;

public static class StudyMaterialActivityFactory
{
    public static StudyActivityDefinition[] Create(
        StudyMaterial material,
        int version
    )
    {
        var (id, module, data, _) = material;
        var pairs = data.Pairs ?? [];
        var questions = data.Questions ?? [];
        var choices = questions
            .Select(
                (q, index) =>
                    Choice(
                        $"question-{index}",
                        q.Prompt!,
                        q.Options!,
                        q.Correct!,
                        q.Explanation
                    )
            )
            .ToArray();

        StudyActivityDefinition Mode(
            string mode,
            StudyQuestion[] items,
            bool separateProgress = false
        ) =>
            new(
                id,
                separateProgress ? id + "/" + mode : id,
                module,
                data.Title!,
                data.Level,
                mode,
                version,
                items
            );

        StudyQuestion[] Sentences(string mode) =>
            pairs
                .Select(
                    (pair, index) =>
                        Text(
                            $"pair-{index}",
                            mode == "listen" ? "Nghe rồi viết lại câu tiếng Anh"
                                : mode == "copy" ? pair.En!
                                : pair.Vi!,
                            mode == "translate"
                                ? [pair.En!, .. pair.Alternates ?? []]
                                : [pair.En!],
                            null,
                            pair.En,
                            pair.En,
                            pair.Vi,
                            "Đối chiếu với câu tham chiếu.",
                            mode == "copy"
                        )
                )
                .ToArray();

        return module switch
        {
            "Typing" =>
            [
                Mode("translate", Sentences("translate")),
                Mode("copy", Sentences("copy")),
                Mode("listen", Sentences("listen")),
            ],
            "Grammar" => WithItems(
                Mode("choice", choices),
                Mode(
                    "fill",
                    questions
                        .Select((q, index) => (q, index))
                        .Where(row =>
                            Regex.Matches(row.q.Prompt!, "_{3,}").Count == 1
                        )
                        .Select(row =>
                            Text(
                                $"question-{row.index}",
                                row.q.Prompt!,
                                [row.q.Correct!],
                                explanation: row.q.Explanation
                            )
                        )
                        .ToArray()
                )
            ),
            "Reading" when material.IsSentenceTranslation =>
            [
                Mode("translate", Sentences("translate")),
            ],
            "Reading" => WithItems(
                Mode(
                    "read",
                    [Confirm("read", "Tôi đã đọc và đối chiếu bản song ngữ.")]
                ),
                Mode("comprehension", choices, true),
                Mode("translate", Sentences("translate"), true)
            ),
            "Pronunciation" => WithItems(
                Mode(
                    "imitate",
                    pairs
                        .Select(
                            (pair, index) =>
                                Confirm(
                                    $"sound-{index}",
                                    "Nghe và nhại lại: " + pair.En,
                                    Sample(pair.En!),
                                    pair.En,
                                    data.Body,
                                    record: true
                                )
                        )
                        .ToArray(),
                    true
                ),
                Mode(
                    "contrast",
                    pairs
                        .SelectMany(
                            (pair, index) =>
                                string.IsNullOrWhiteSpace(pair.Vi)
                                    ? []
                                    : Contrast(pair, index)
                        )
                        .ToArray(),
                    true
                )
            ),
            "Video" => WithItems(
                Mode("dictation", VideoItems(pairs, "dictation"), true),
                Mode("shadowing", VideoItems(pairs, "shadowing"), true),
                Mode("quiz", VideoItems(pairs, "quiz"), true),
                Mode("translate", VideoItems(pairs, "translate"), true)
            ),
            _ => [],
        };
    }

    private static StudyActivityDefinition[] WithItems(
        params StudyActivityDefinition[] modes
    ) => modes.Where(mode => mode.Items.Length > 0).ToArray();

    private static StudyQuestion[] Contrast(StudyMaterialPair pair, int index)
    {
        const string prompt = "Nghe và chọn từ bạn nghe được";
        string[] options =
            index % 2 == 0 ? [pair.Vi!, pair.En!] : [pair.En!, pair.Vi!];
        return
        [
            Choice(
                $"sound-{index}-a",
                prompt,
                options,
                pair.En!,
                "Từ mẫu: " + pair.En,
                Sample(pair.En!)
            ),
            Choice(
                $"sound-{index}-b",
                prompt,
                options.Reverse().ToArray(),
                pair.Vi!,
                "Từ đối chiếu: " + pair.Vi,
                Sample(pair.Vi!)
            ),
        ];
    }

    private static string Sample(string word) =>
        word is "live" or "leave" ? "I " + word + "." : word;

    private static StudyQuestion[] VideoItems(
        StudyMaterialPair[] pairs,
        string mode
    )
    {
        if (
            mode == "quiz"
            && pairs.Select(pair => pair.Vi).Distinct().Count() < 2
        )
            return [];
        return pairs
            .Select(
                (pair, index) =>
                {
                    var id = $"cue-{index}";
                    if (mode == "shadowing")
                        return Confirm(
                            id,
                            $"Nghe và nhại lại đoạn {index + 1}",
                            pair.En,
                            pair.En,
                            pair.Vi,
                            true,
                            index,
                            pair.Vi
                        );
                    if (mode != "quiz")
                        return Text(
                            id,
                            mode == "translate"
                                ? pair.Vi!
                                : $"Nghe và chép lại đoạn {index + 1}",
                            [pair.En!, .. pair.Alternates ?? []],
                            index,
                            pair.En,
                            pair.En,
                            pair.Vi,
                            pair.Vi
                        );
                    var options = pairs
                        .Select(other => other.Vi!)
                        .Where(vi => vi != pair.Vi)
                        .Distinct()
                        .Take(3)
                        .ToList();
                    options.Insert(index % (options.Count + 1), pair.Vi!);
                    return Choice(
                        id,
                        "Chọn nghĩa của câu vừa nghe",
                        options.ToArray(),
                        pair.Vi!,
                        pair.Vi,
                        pair.En,
                        index
                    );
                }
            )
            .ToArray();
    }

    private static StudyQuestion Text(
        string id,
        string prompt,
        string[] accepted,
        int? cue = null,
        string? audio = null,
        string? reference = null,
        string? translation = null,
        string? explanation = null,
        bool visible = false
    ) =>
        new(
            id,
            "text",
            prompt,
            null,
            null,
            accepted,
            audio,
            reference,
            translation,
            explanation,
            cue,
            false,
            null,
            null,
            null,
            visible
        );

    private static StudyQuestion Choice(
        string id,
        string prompt,
        string[] options,
        string correct,
        string? explanation,
        string? audio = null,
        int? cue = null
    ) =>
        new(
            id,
            "choice",
            prompt,
            options,
            correct,
            null,
            audio,
            null,
            null,
            explanation,
            cue,
            false,
            null,
            null,
            null,
            false
        );

    private static StudyQuestion Confirm(
        string id,
        string prompt,
        string? audio = null,
        string? reference = null,
        string? explanation = null,
        bool record = false,
        int? cue = null,
        string? translation = null
    ) =>
        new(
            id,
            "confirm",
            prompt,
            null,
            null,
            null,
            audio,
            reference,
            translation,
            explanation,
            cue,
            record,
            null,
            null,
            null,
            false
        );
}
