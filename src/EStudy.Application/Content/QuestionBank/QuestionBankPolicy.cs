using EStudy.Application.Common;
using EStudy.Application.Identity;
using EStudy.Domain.Content;

namespace EStudy.Application.Content.QuestionBank;

public static class QuestionBankPolicy
{
    public static IReadOnlyList<string> Levels { get; } =
        Array.AsReadOnly<string>(["A1", "A2", "B1", "B2", "C1"]);

    public static void RequireAuthor(Actor actor)
    {
        if (actor.AccountKind != "Teacher" || !actor.Has(Permissions.Create))
            throw new UseCaseException(
                403,
                "academic.question_bank_forbidden",
                "Bạn không có quyền soạn câu hỏi."
            );
    }

    public static bool CanUseInQuiz(QuestionBankEntry entry) =>
        Levels.Contains(entry.Level, StringComparer.Ordinal)
        && HasFourOptions(
            entry.Options.Select(option => option?.Trim()).ToArray()
        )
        && entry.CorrectIndex is >= 0 and <= 3
        && entry.Passage is null
        && entry.AudioAssetId is null;

    public static bool HasFourOptions(string?[]? options) =>
        options is { Length: 4 }
        && options.All(option => option is { Length: >= 1 and <= 600 })
        && options.Distinct(StringComparer.OrdinalIgnoreCase).Count() == 4;

    public static string RequiredLevel(string? value) =>
        value?.Trim().ToUpperInvariant() is { } level
        && Levels.Contains(level, StringComparer.Ordinal)
            ? level
            : throw Invalid("Chọn trình độ từ A1 đến C1.");

    public static string Required(string? value, int max)
    {
        var text = value?.Trim();
        if (string.IsNullOrEmpty(text))
            throw Invalid("Điền đầy đủ thông tin câu hỏi.");
        if (text.Length > max)
            throw Invalid("Nội dung câu hỏi vượt độ dài cho phép.");
        return text;
    }

    public static UseCaseException Invalid(string message) =>
        new(400, "academic.invalid", message);

    public static UseCaseException Missing() =>
        new(
            404,
            "academic.not_found",
            "Không tìm thấy nội dung hoặc phiên học."
        );

    public static UseCaseException Conflict() =>
        new(
            409,
            "academic.question_changed",
            "Câu hỏi đã thay đổi. Hãy tải lại."
        );
}
