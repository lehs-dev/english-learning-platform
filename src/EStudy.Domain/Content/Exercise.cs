namespace EStudy.Domain.Content;

public sealed class Exercise
{
    private Exercise() { }

    internal Exercise(
        Guid id,
        Guid blockId,
        string evaluatorVersion,
        string answerJson,
        string? feedback,
        bool required,
        int maxPoints,
        string? hint = null
    )
    {
        Id = id;
        BlockId = blockId;
        EvaluatorVersion = evaluatorVersion;
        AnswerJson = answerJson;
        Feedback = feedback;
        Required = required;
        MaxPoints = maxPoints;
        Hint = hint;
    }

    public Guid Id { get; private set; }
    public Guid BlockId { get; private set; }
    public string EvaluatorVersion { get; private set; } = null!;
    public string AnswerJson { get; private set; } = null!;
    public string? Feedback { get; private set; }
    public string? Hint { get; private set; }
    public bool Required { get; private set; }
    public int MaxPoints { get; private set; }

    internal Exercise CopyForDraft(Guid id, Guid blockId) =>
        new(
            id,
            blockId,
            EvaluatorVersion,
            AnswerJson,
            Feedback,
            Required,
            MaxPoints,
            Hint
        );

    internal void ChangeTypingAnswer(string answerJson)
    {
        EvaluatorVersion = ExerciseSchema.NormalizedTypingVersion;
        AnswerJson = answerJson;
    }

    internal void ChangeQuizRubric(string answerJson, int questionCount)
    {
        AnswerJson = answerJson;
        MaxPoints = questionCount;
    }
}
