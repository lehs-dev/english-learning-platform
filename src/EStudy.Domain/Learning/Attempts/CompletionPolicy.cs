namespace EStudy.Domain.Learning.Attempts;

public static class CompletionPolicy
{
    public static AttemptEvaluation Evaluate(
        AttemptMaterial material,
        IReadOnlyCollection<BlockResult> results
    )
    {
        var byBlock = results.ToDictionary(result => result.BlockId);
        int count = 0,
            done = 0,
            content = 0,
            contentDone = 0,
            quizzes = 0,
            quizDone = 0;
        int scored = 0,
            answered = 0,
            correct = 0;
        foreach (var block in material.Blocks)
        {
            var result = byBlock.GetValueOrDefault(block.BlockId);
            var finished =
                result?.DoneAt is not null
                && (block.Kind != "Quiz" || result.ChoiceNo.HasValue);
            if (block.IsScored && (block.Required || finished))
            {
                scored++;
                if (finished)
                {
                    answered++;
                    if (result!.IsCorrect == true)
                        correct++;
                }
            }
            if (!block.Required)
                continue;
            count++;
            if (finished)
                done++;
            if (block.Kind == "Quiz")
            {
                quizzes++;
                if (finished)
                    quizDone++;
            }
            else if (block.Kind is "Text" or "Video" or "Audio")
            {
                content++;
                if (finished)
                    contentDone++;
            }
        }
        var canComplete = material.CompletionRule switch
        {
            "AllRequired" => count > 0 && done == count,
            "ContentOrQuiz" when material.Module == "Class" => (
                content > 0 && contentDone == content
            ) || (quizzes > 0 && quizDone == quizzes),
            _ => false,
        };
        return new(
            count,
            done,
            canComplete,
            answered == 0 ? null : decimal.Round(100m * correct / scored, 6),
            canComplete
                && scored > 0
                && correct == scored
                && !results.Any(result => result.Revealed)
        );
    }
}
