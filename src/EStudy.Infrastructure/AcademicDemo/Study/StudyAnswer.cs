using EStudy.Domain.Content;
using static EStudy.Infrastructure.AcademicDemo.AcademicStudy;

namespace EStudy.Infrastructure.AcademicDemo;

internal sealed record StudyAnswer(
    string Value,
    bool? Correct,
    int? Earned,
    bool Assisted,
    bool Skipped,
    DateTimeOffset AnsweredAt
)
{
    internal static StudyAnswer Evaluate(
        StudyItem item,
        string value,
        bool skip,
        bool assisted,
        DateTimeOffset now
    )
    {
        if (item.Type is "confirm" or "rating")
        {
            if (skip || (item.Type == "confirm" && value != "confirmed"))
                throw Invalid("Cần xác nhận trước khi tiếp tục.");
            return new(value, null, null, false, false, now);
        }
        if (!skip && string.IsNullOrWhiteSpace(value))
            throw Invalid("Hãy nhập hoặc chọn đáp án.");
        if (
            !skip
            && item.Type == "choice"
            && item.Options?.Contains(value) != true
        )
            throw Invalid("Đáp án không nằm trong các lựa chọn.");
        var correct =
            !skip
            && (
                item.Type == "choice"
                    ? value == item.Correct
                    : item.Accepted?.Any(expected =>
                        ExerciseEvaluator.NormalizeTypingAnswer(expected)
                        == ExerciseEvaluator.NormalizeTypingAnswer(value)
                    ) == true
            );
        return new(
            skip ? "" : value,
            correct,
            correct && !assisted ? 1 : 0,
            assisted,
            skip,
            now
        );
    }
}
