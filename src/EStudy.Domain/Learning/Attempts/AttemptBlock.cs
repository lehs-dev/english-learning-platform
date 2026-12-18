using EStudy.Domain.Common;
using EStudy.Domain.Content;

namespace EStudy.Domain.Learning.Attempts;

// Lesson data used for grading. Learner projections must omit the answer key.
public sealed record AttemptBlock(
    long BlockId,
    long VersionId,
    int SortNo,
    string Kind,
    bool Required,
    string? TextEn = null,
    string? TextVi = null,
    string? Hint = null,
    string? Explanation = null,
    long? AssetId = null,
    long? SenseId = null,
    long? SoundId = null,
    int? StartMs = null,
    int? EndMs = null,
    IReadOnlyList<AttemptOption>? Options = null,
    IReadOnlyList<string>? Accepted = null,
    string? AssetKind = null
)
{
    public bool IsTextAnswer => Kind is "Typing" or "Translation";
    public bool IsScored => Kind == "Quiz" || IsTextAnswer;

    public string? StudyHint =>
        Hint
        ?? Kind switch
        {
            "Typing" =>
                "Kiểm tra chính tả từng từ. Nếu là một câu, chú ý chủ ngữ và dạng động từ.",
            "Translation" =>
                "Tách câu thành từng cụm ý. Kiểm tra thì của động từ và thứ tự từ.",
            "Quiz" =>
                "Đọc cả câu với từng lựa chọn và loại những đáp án không phù hợp ngữ cảnh.",
            _ => null,
        };

    public string Solution(string mode) =>
        (
            Kind == "Quiz"
                ? Options?.SingleOrDefault(option => option.IsCorrect)?.Label
            : IsTextAnswer ? (mode == "EnVi" ? TextVi : TextEn)
            : null
        )
        ?? throw new DomainException(
            "learning.no_solution",
            "No solution is available."
        );

    internal bool Grade(string mode, short? choiceNo, string? text)
    {
        if (Kind == "Quiz" && text is null && choiceNo is not null)
            return Options
                ?.SingleOrDefault(option => option.ChoiceNo == choiceNo)
                ?.IsCorrect
                ?? throw InvalidAnswer();
        if (
            !IsTextAnswer
            || choiceNo is not null
            || string.IsNullOrWhiteSpace(text)
        )
            throw InvalidAnswer();
        var actual = ExerciseEvaluator.NormalizeTypingAnswer(text);
        if (actual.Length == 0)
            throw InvalidAnswer();
        // AcceptedJson is the set of English alternatives, never Vietnamese targets.
        return actual == ExerciseEvaluator.NormalizeTypingAnswer(Solution(mode))
            || mode != "EnVi"
                && Accepted?.Any(value =>
                    actual == ExerciseEvaluator.NormalizeTypingAnswer(value)
                ) == true;
    }

    private static DomainException InvalidAnswer() =>
        new(
            "learning.invalid_answer",
            "Provide a valid answer for this block."
        );
}
