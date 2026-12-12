namespace EStudy.Application.Content.QuestionBank;

public sealed record SaveQuestionRequest(
    string? Prompt,
    string[]? Options,
    int? CorrectIndex,
    Guid? Revision,
    string? Passage = null,
    Guid? AudioAssetId = null,
    string? Level = null
)
{
    public string? Explanation
    {
        get;
        init
        {
            field = value;
            ExplanationSpecified = true;
        }
    }

    internal bool ExplanationSpecified { get; private set; }
}
