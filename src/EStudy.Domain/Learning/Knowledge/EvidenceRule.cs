using EStudy.Domain.Content;
using EStudy.Domain.Learning.Attempts;

namespace EStudy.Domain.Learning.Knowledge;

public static class EvidenceRule
{
    public static string Skill(string mode, string kind) =>
        mode switch
        {
            "Dictation" => "Listening",
            "EnVi" => "Translation",
            "ViEn" => "Writing",
            "Read" => "Reading",
            "Flashcards" or "Deep" => "Recall",
            "Shadowing" or "ListenSpeak" => "Sound",
            _ when kind == "Quiz" => "Recognition",
            _ when kind == "Typing" => "Writing",
            _ => "Exposure",
        };

    public static string Outcome(
        string relation,
        string? errorPattern,
        LearningAttempt a,
        AttemptBlock b,
        BlockResult r
    )
    {
        if (
            relation != "Target"
            || !b.IsScored
            || r.IsCorrect == null
            || a.Mode is "Read" or "Shadowing" or "ListenSpeak"
        )
            return "Seen";
        if (a.Intent == "Practice" || a.RetryOfId != null)
            return "Practice";
        if (r.HintUsed || r.Revealed || r.TryCount != 1)
            return "Assisted";
        if (r.IsCorrect == true)
            return
                b.IsTextAnswer
                && ExerciseEvaluator.NormalizeTypingAnswer(r.AnswerText ?? "")
                    != ExerciseEvaluator.NormalizeTypingAnswer(
                        b.Solution(a.Mode)
                    )
                ? "Seen"
                : "Correct";
        if (
            b.Kind == "Quiz"
            || !string.IsNullOrWhiteSpace(errorPattern)
                && ExerciseEvaluator.NormalizeTypingAnswer(errorPattern)
                    == ExerciseEvaluator.NormalizeTypingAnswer(
                        r.AnswerText ?? ""
                    )
        )
            return "Miss";
        return "Seen";
    }
}
