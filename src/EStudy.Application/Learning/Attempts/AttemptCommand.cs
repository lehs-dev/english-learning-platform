namespace EStudy.Application.Learning.Attempts;

public sealed record AttemptCommand(
    long AttemptId,
    string RequestKey,
    string Kind,
    byte[] ExpectedStamp,
    long? BlockId = null,
    short? ChoiceNo = null,
    string? AnswerText = null,
    int? PositionMs = null,
    string? EndReason = null
);
