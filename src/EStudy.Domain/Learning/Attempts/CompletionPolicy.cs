namespace EStudy.Domain.Learning.Attempts;

public static class CompletionPolicy
{
    public static AttemptEvaluation Evaluate(
        AttemptMaterial material,
        IReadOnlyCollection<BlockResult> results,
        string mode
    )
    {
        var byBlock = results.ToDictionary(result => result.BlockId);
        var manual =
            material.Module == "Class"
            && material.ClassId.HasValue
            && material.CompletionRule == "Manual";
        if (manual)
            return new(0, 0, material.Blocks.Count > 0, null, false);
        int count = 0,
            done = 0;
        int scored = 0,
            answered = 0,
            correct = 0;
        foreach (var block in material.Blocks)
        {
            var result = byBlock.GetValueOrDefault(block.BlockId);
            var finished =
                result?.DoneAt is not null
                && (block.Kind != "Quiz" || result.ChoiceNo.HasValue);
            if (
                mode != "Read"
                && block.IsScored
                && (block.Required || finished)
            )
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
        }
        var canComplete =
            material.Module != "Class"
            && material.ClassId is null
            && material.CompletionRule == "AllRequired"
            && count > 0
            && done == count;
        return new(
            count,
            done,
            canComplete,
            answered == 0 ? null : decimal.Round(100m * correct / scored, 6),
            canComplete
                && scored > 0
                && correct == scored
                && !results.Any(result =>
                    result.Revealed || result.TryCount > 1
                )
        );
    }
}
