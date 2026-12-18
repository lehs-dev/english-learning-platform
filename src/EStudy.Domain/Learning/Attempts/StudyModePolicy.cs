using EStudy.Domain.Common;

namespace EStudy.Domain.Learning.Attempts;

public static class StudyModePolicy
{
    public static string Resolve(
        AttemptMaterial material,
        string requested,
        string intent
    )
    {
        var blocks = material.Blocks;
        bool Has(string kind) => blocks.Any(b => b.Kind == kind);
        var mode =
            requested == "Standard"
                ? material.RetryMode ?? DefaultMode(material)
                : requested;
        var supported =
            material.RetryMode != null
                ? blocks.All(b => b.IsScored)
                : material.Module switch
                {
                    "Typing" => mode is "Typing" or "Dictation" or "Shadowing"
                        && Has("Typing"),
                    "Vocab" => mode == "Quiz"
                        || mode is "Flashcards" or "Deep" && Has("Card"),
                    "Grammar" => mode is "Standard" or "Quiz",
                    "Pronounce" => mode is "ListenSpeak" or "Shadowing"
                        && (Has("Audio") || Has("Sound")),
                    "Sentence" => mode is "EnVi" or "ViEn"
                        && Has("Translation"),
                    "Passage" or "News" => mode switch
                    {
                        "Read" => (
                            Has("Text") || Has("Document") || Has("Translation")
                        )
                            && !blocks.Any(b =>
                                b.Required
                                && b.IsScored
                                && b.Kind != "Translation"
                            ),
                        "EnVi" or "ViEn" => Has("Translation"),
                        _ => false,
                    },
                    "Video" => mode == "Quiz"
                        || mode == "Standard" && Has("Video"),
                    "Class" => mode == "Standard"
                        && blocks.All(b =>
                            b.Kind
                                is "Text"
                                    or "Document"
                                    or "Video"
                                    or "Audio"
                                    or "Quiz"
                        ),
                    _ => false,
                };
        if (
            !supported
            || intent is not ("Study" or "Practice" or "Test")
            || intent == "Test"
                && (mode == "Read" || !blocks.Any(b => b.IsScored))
            || material.RetryMode is { } original && original != mode
            || mode == "Quiz" && !Has("Quiz")
        )
            throw new DomainException(
                "learning.invalid_mode",
                "Unsupported mode or intent for this lesson."
            );

        if (
            material.Module == "Typing"
            && mode is "Dictation" or "Shadowing"
            && blocks.Any(b =>
                b.Kind == "Typing"
                && (b.AssetId is not > 0 || b.AssetKind != "Audio")
            )
        )
            throw new DomainException(
                "learning.audio_required",
                "Each listening prompt needs an audio recording."
            );

        foreach (var block in blocks.Where(b => b.Kind == "Quiz"))
        {
            if (
                string.IsNullOrWhiteSpace(block.TextEn)
                    && string.IsNullOrWhiteSpace(block.TextVi)
                || block.Options is not { Count: >= 2 } options
                || options.Any(o =>
                    o.ChoiceNo <= 0 || string.IsNullOrWhiteSpace(o.Label)
                )
                || options.Select(o => o.ChoiceNo).Distinct().Count()
                    != options.Count
                || options.Count(o => o.IsCorrect) != 1
            )
                throw new DomainException(
                    "learning.invalid_quiz",
                    "A question needs distinct choices and one correct answer."
                );
        }
        return mode;
    }

    private static string DefaultMode(AttemptMaterial material) =>
        material.Module switch
        {
            "Typing" => "Typing",
            "Vocab" => material.Blocks.Any(b => b.Kind == "Card")
                ? "Flashcards"
                : "Quiz",
            "Pronounce" => "ListenSpeak",
            "Sentence" => "ViEn",
            "Passage" or "News" => material.Blocks.Any(b =>
                b.Required && b.Kind == "Translation"
            )
                ? "ViEn"
                : "Read",
            _ => "Standard",
        };

    // Reading a translation can be useful practice, but cannot replace graded work.
    public static bool CountsForStudy(AttemptMaterial material, string mode) =>
        material.Module != "Class"
        && material.ClassId is null
        && material.RetryOfId is null
        && !(
            mode == "Read" && material.Blocks.Any(b => b.Required && b.IsScored)
        );
}
