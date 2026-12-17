namespace EStudy.Application.Learning.Attempts;

public sealed record AttemptView(
    AttemptResponse Attempt,
    string Title,
    string Mode,
    string Intent,
    long? RetryOfId,
    IReadOnlyList<AttemptBlockView> Blocks,
    long? StudyTaskId,
    string CompletionRule,
    DateTime? EndedAt,
    bool CountsForStudy
);
