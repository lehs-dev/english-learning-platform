using System.Text.Json;
using System.Text.RegularExpressions;
using EStudy.Domain.Common;
using EStudy.Domain.Retention;
using static EStudy.Infrastructure.AcademicDemo.AcademicCatalog;

namespace EStudy.Infrastructure.AcademicDemo;

public sealed record StudyMaterialContent(string? Title, string? Level = null, string? Topic = null, string? Body = null,
    string? Symbol = null, string[]? Examples = null, string[]? Notes = null, StudyMaterialPair[]? Pairs = null,
    StudyMaterialQuestion[]? Questions = null, string? MediaKey = null, StudyWordContent? Word = null);

public sealed record StudyMaterialPair(string? En, string? Vi, string[]? Alternates = null);
public sealed record StudyMaterialQuestion(string? Prompt, string[]? Options, string? Correct, string? Explanation);
public sealed record StudyWordContent(string? Term, string? Meaning, string? PartOfSpeech, string? Ipa,
    string? Example, string? ExampleTranslation);

internal sealed record StudyMaterial(string Id, string Module, StudyMaterialContent Data, Guid? VocabularyEntryId = null)
{
    public bool IsSentenceTranslation => Id.StartsWith("luyen-dich-thuat/tung-cau/", StringComparison.Ordinal);
}

public sealed class AcademicMaterialCatalog
{
    internal IReadOnlyDictionary<string, StudyMaterial> Lessons { get; }
    internal IReadOnlyDictionary<string, StudyVideo> Videos { get; }

    public AcademicMaterialCatalog()
    {
        using var stream = typeof(AcademicMaterialCatalog).Assembly
            .GetManifestResourceStream("EStudy.Infrastructure.AcademicDemo.study-materials.json")!;
        var fixture = JsonSerializer.Deserialize<MaterialFixture>(stream, Json)!;
        Lessons = fixture.Materials.ToDictionary(row => row.Id, StringComparer.Ordinal);
        Videos = fixture.Media.ToDictionary(row => row.Key, StringComparer.Ordinal);
    }

    private sealed record MaterialFixture(StudyMaterial[] Materials, StudyVideo[] Media);
}

internal sealed record StudyVideo(string Key, string Title, string Path, int Duration, StudyVideoCue[] Cues);
internal sealed record StudyVideoCue(decimal Start, decimal End);

internal static class AcademicMaterialContent
{
    private static readonly string[] Levels = ["A1", "A2", "B1", "B2", "C1", "C2", "—"];
    private static readonly string[] VocabularyTopics =
        ["Travel", "Daily life", "Food and drink", "People", "Education", "Work", "Health", "Nature"];

    internal static StudyMaterialContent Normalize(string module, StudyMaterialContent data)
    {
        var level = Optional(data.Level, 3, "Trình độ");
        if (level is not null && !Levels.Contains(level))
            throw AcademicStudy.Invalid("Trình độ không hợp lệ.");
        var topic = Optional(data.Topic, 120, "Chủ đề");
        if (module == "Vocabulary")
        {
            var word = data.Word ?? throw AcademicStudy.Invalid("Nhập nội dung từ vựng.");
            var term = Required(word.Term, 200, "Từ tiếng Anh");
            try
            {
                VocabularyEntry.NormalizeTerm(term);
            }
            catch (DomainException) { throw AcademicStudy.Invalid("Từ tiếng Anh có ký tự không hợp lệ."); }
            if (topic is not null && !VocabularyTopics.Contains(topic))
                throw AcademicStudy.Invalid("Chủ đề từ vựng không hợp lệ.");
            return new(term, level, topic, Word: new(term, SingleLine(word.Meaning, 1000, "Nghĩa tiếng Việt"),
                SingleLine(word.PartOfSpeech, 32, "Từ loại"), SingleLine(word.Ipa, 120, "Phiên âm"),
                SingleLine(word.Example, 800, "Ví dụ"), SingleLine(word.ExampleTranslation, 800, "Bản dịch ví dụ")));
        }

        var title = Required(data.Title, 160, "Tên bài");
        var pairs = Bounded(data.Pairs, 40, "40 đoạn hoặc cặp câu").Select(pair =>
        {
            if (pair is null)
                throw AcademicStudy.Invalid("Cặp nội dung không hợp lệ.");
            return new StudyMaterialPair(Optional(pair.En, 2000, "Nội dung tiếng Anh"),
                Optional(pair.Vi, 2000, "Bản dịch hoặc từ đối chiếu"), Lines(pair.Alternates, 8, 2000, "Đáp án tham chiếu"));
        }).ToArray();
        var questions = Bounded(data.Questions, 40, "40 câu hỏi").Select(question =>
        {
            if (question is null)
                throw AcademicStudy.Invalid("Câu hỏi không hợp lệ.");
            return new StudyMaterialQuestion(Optional(question.Prompt, 1000, "Câu hỏi"),
                Lines(question.Options, 6, 500, "Phương án"), Optional(question.Correct, 500, "Đáp án"),
                Optional(question.Explanation, 1500, "Giải thích"));
        }).ToArray();
        return new(title, level, topic, Optional(data.Body, 5000, "Nội dung bài"),
            Optional(data.Symbol, 24, "Ký hiệu âm"), Lines(data.Examples, 20, 500, "Ví dụ"),
            Lines(data.Notes, 20, 500, "Ghi chú"), pairs, questions, Optional(data.MediaKey, 90, "Video"));
    }

    internal static void RequirePublishable(StudyMaterial material, AcademicMaterialCatalog source)
    {
        var data = material.Data;
        var pairs = data.Pairs ?? [];
        var questions = data.Questions ?? [];
        if (material.Module == "Vocabulary")
        {
            Required(data.Word?.Meaning, 1000, "Nghĩa tiếng Việt");
            return;
        }
        if (material.Module == "Grammar" && (string.IsNullOrWhiteSpace(data.Body) || questions.Length == 0))
            throw AcademicStudy.Invalid("Bài ngữ pháp cần có lý thuyết và ít nhất một câu hỏi.");
        if (material.Module == "Pronunciation" && (string.IsNullOrWhiteSpace(data.Symbol) || string.IsNullOrWhiteSpace(data.Body)))
            throw AcademicStudy.Invalid("Bài phát âm cần có ký hiệu và hướng dẫn.");
        if (material.Module is "Typing" or "Reading" or "Pronunciation" or "Video" && pairs.Length == 0)
            throw AcademicStudy.Invalid("Thêm ít nhất một cặp nội dung trước khi công bố.");
        if (pairs.Any(pair => string.IsNullOrWhiteSpace(pair.En) || material.Module != "Pronunciation" && string.IsNullOrWhiteSpace(pair.Vi)))
            throw AcademicStudy.Invalid("Nhập đủ nội dung tiếng Anh và bản dịch cho từng đoạn.");
        if (material.Module == "Pronunciation" && pairs.Any(pair => pair.Vi == pair.En))
            throw AcademicStudy.Invalid("Từ đối chiếu phải khác từ mẫu.");
        if (questions.Any(q => string.IsNullOrWhiteSpace(q.Prompt) || q.Options is not { Length: >= 2 } ||
            q.Options.Distinct(StringComparer.Ordinal).Count() != q.Options.Length ||
            !q.Options.Contains(q.Correct, StringComparer.Ordinal)))
            throw AcademicStudy.Invalid("Mỗi câu hỏi cần từ hai lựa chọn khác nhau và một đáp án đúng.");
        if (material.Module == "Video" && (data.MediaKey is null ||
            !source.Videos.TryGetValue(data.MediaKey, out var video) || video.Cues.Length != pairs.Length))
            throw AcademicStudy.Invalid("Chọn video có sẵn và nhập lời thoại theo số đoạn của video.");
    }

    internal static Activity[] Activities(StudyMaterial material, int version)
    {
        var (id, module, data, _) = material;
        var pairs = data.Pairs ?? [];
        var questions = data.Questions ?? [];
        var choices = questions.Select((q, index) => Choice($"question-{index}", q.Prompt!, q.Options!,
            q.Correct!, q.Explanation)).ToArray();

        Activity Mode(string mode, Item[] items, bool separateProgress = false) =>
            new(id, separateProgress ? id + "/" + mode : id, module, data.Title!, data.Level, mode, version, items);

        Item[] Sentences(string mode) => pairs.Select((pair, index) =>
            Text($"pair-{index}", mode == "listen" ? "Nghe rồi viết lại câu tiếng Anh" : mode == "copy" ? pair.En! : pair.Vi!,
                mode == "translate" ? [pair.En!, .. pair.Alternates ?? []] : [pair.En!], null, pair.En, pair.En, pair.Vi,
                "Đối chiếu với câu tham chiếu.", mode == "copy")).ToArray();

        return module switch
        {
            "Typing" => [Mode("translate", Sentences("translate")), Mode("copy", Sentences("copy")), Mode("listen", Sentences("listen"))],
            "Grammar" => WithItems(Mode("choice", choices), Mode("fill", questions.Select((q, index) => (q, index))
                .Where(row => Regex.Matches(row.q.Prompt!, "_{3,}").Count == 1)
                .Select(row => Text($"question-{row.index}", row.q.Prompt!, [row.q.Correct!], explanation: row.q.Explanation)).ToArray())),
            "Reading" when material.IsSentenceTranslation => [Mode("translate", Sentences("translate"))],
            "Reading" => WithItems(Mode("read", [Confirm("read", "Tôi đã đọc và đối chiếu bản song ngữ.")]),
                Mode("comprehension", choices, true), Mode("translate", Sentences("translate"), true)),
            "Pronunciation" => WithItems(Mode("imitate", pairs.Select((pair, index) => Confirm($"sound-{index}",
                "Nghe và nhại lại: " + pair.En, Sample(pair.En!), pair.En, data.Body, record: true)).ToArray(), true),
                Mode("contrast", pairs.SelectMany((pair, index) =>
                    string.IsNullOrWhiteSpace(pair.Vi) ? [] : Contrast(pair, index)).ToArray(), true)),
            "Video" => WithItems(Mode("dictation", VideoItems(pairs, "dictation"), true),
                Mode("shadowing", VideoItems(pairs, "shadowing"), true), Mode("quiz", VideoItems(pairs, "quiz"), true),
                Mode("translate", VideoItems(pairs, "translate"), true)),
            _ => [],
        };
    }

    private static Activity[] WithItems(params Activity[] modes) => modes.Where(mode => mode.Items.Length > 0).ToArray();

    private static Item[] Contrast(StudyMaterialPair pair, int index)
    {
        const string prompt = "Nghe và chọn từ bạn nghe được";
        string[] options = index % 2 == 0 ? [pair.Vi!, pair.En!] : [pair.En!, pair.Vi!];
        return
        [
            Choice($"sound-{index}-a", prompt, options, pair.En!, "Từ mẫu: " + pair.En, Sample(pair.En!)),
            Choice($"sound-{index}-b", prompt, options.Reverse().ToArray(), pair.Vi!, "Từ đối chiếu: " + pair.Vi, Sample(pair.Vi!)),
        ];
    }

    private static string Sample(string word) => word is "live" or "leave" ? "I " + word + "." : word;

    private static Item[] VideoItems(StudyMaterialPair[] pairs, string mode)
    {
        if (mode == "quiz" && pairs.Select(pair => pair.Vi).Distinct().Count() < 2)
            return [];
        return pairs.Select((pair, index) =>
        {
            var id = $"cue-{index}";
            if (mode == "shadowing")
                return Confirm(id, $"Nghe và nhại lại đoạn {index + 1}", pair.En, pair.En, pair.Vi, true, index, pair.Vi);
            if (mode != "quiz")
                return Text(id, mode == "translate" ? pair.Vi! : $"Nghe và chép lại đoạn {index + 1}",
                    [pair.En!, .. pair.Alternates ?? []], index, pair.En, pair.En, pair.Vi, pair.Vi);
            var options = pairs.Select(other => other.Vi!).Where(vi => vi != pair.Vi).Distinct().Take(3).ToList();
            options.Insert(index % (options.Count + 1), pair.Vi!);
            return Choice(id, "Chọn nghĩa của câu vừa nghe", options.ToArray(), pair.Vi!, pair.Vi, pair.En, index);
        }).ToArray();
    }

    private static Item Text(string id, string prompt, string[] accepted, int? cue = null, string? audio = null,
        string? reference = null, string? translation = null, string? explanation = null, bool visible = false) =>
        new(id, "text", prompt, null, null, accepted, audio, reference, translation, explanation, cue, false, null, null, null, visible);

    private static Item Choice(string id, string prompt, string[] options, string correct, string? explanation,
        string? audio = null, int? cue = null) =>
        new(id, "choice", prompt, options, correct, null, audio, null, null, explanation, cue, false, null, null, null, false);

    private static Item Confirm(string id, string prompt, string? audio = null, string? reference = null,
        string? explanation = null, bool record = false, int? cue = null, string? translation = null) =>
        new(id, "confirm", prompt, null, null, null, audio, reference, translation, explanation, cue, record, null, null, null, false);

    private static T[] Bounded<T>(T[]? values, int max, string description) => (values?.Length ?? 0) <= max
        ? values ?? [] : throw AcademicStudy.Invalid("Tối đa " + description + ".");

    private static string[] Lines(string[]? values, int count, int max, string name) =>
        Bounded(values, count, $"{count} mục cho {name}").Select(value => Optional(value, max, name)).OfType<string>().ToArray();

    private static string Required(string? value, int max, string name) =>
        Optional(value, max, name) ?? throw AcademicStudy.Invalid(name + " là bắt buộc.");

    private static string? SingleLine(string? value, int max, string name)
    {
        var text = Optional(value, max, name);
        if (text?.Any(char.IsControl) == true)
            throw AcademicStudy.Invalid(name + " chỉ nhận văn bản một dòng.");
        return text;
    }

    private static string? Optional(string? value, int max, string name)
    {
        var text = value?.Trim();
        if (text is { Length: > 0 } && (text.Length > max || text.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t'))))
            throw AcademicStudy.Invalid($"{name} tối đa {max} ký tự và phải là văn bản.");
        return string.IsNullOrEmpty(text) ? null : text;
    }
}
