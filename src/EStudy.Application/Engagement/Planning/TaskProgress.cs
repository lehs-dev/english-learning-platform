namespace EStudy.Application.Engagement.Planning;

public sealed record TaskProgress(
    long StudyTaskId,
    long PlanId,
    long LessonId,
    DateOnly StudyDate,
    short SortNo,
    short BudgetMinutes,
    long? CompletedAttemptId,
    DateTime? CompletedAt,
    DateOnly? CompletedOn,
    string Title,
    byte[] Stamp,
    long? ReplacesTaskId,
    bool Exempt
);
